using Dapper;
using System.Data;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class MemberRepository(DbHelper dbHelper) : IMemberRepository
{
    private const string ListSelect = @"SELECT m.MemberId, m.MemberCode, m.FullName, mt.TypeName AS MemberTypeName,
        m.Email, m.Phone, m.Organization, m.RegisteredAt, m.ExpiredAt, m.MemberStatus,
        (SELECT COUNT(*) FROM dbo.LoanItems li INNER JOIN dbo.Loans l ON l.LoanId=li.LoanId
         WHERE l.MemberId=m.MemberId AND li.ItemStatus='Borrowed') AS CurrentBorrowingCount
        FROM dbo.Members m INNER JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId";

    public async Task<(IList<MemberListDto> Items, int TotalCount)> SearchAsync(MemberSearchFilter filter)
    {
        using var db = dbHelper.GetConnection();
        var where = @" WHERE (@Keyword IS NULL OR m.MemberCode LIKE @LikeKeyword OR m.FullName LIKE @LikeKeyword
            OR m.Email LIKE @LikeKeyword OR m.Phone LIKE @LikeKeyword OR m.Organization LIKE @LikeKeyword)
            AND (@MemberTypeId IS NULL OR m.MemberTypeId=@MemberTypeId)
            AND (@MemberStatus IS NULL OR (@MemberStatus='Expired' AND m.MemberStatus='Active' AND m.ExpiredAt IS NOT NULL AND CAST(m.ExpiredAt AS date)<CAST(GETDATE() AS date)) OR (@MemberStatus='Active' AND m.MemberStatus='Active' AND (m.ExpiredAt IS NULL OR CAST(m.ExpiredAt AS date)>=CAST(GETDATE() AS date))) OR (@MemberStatus NOT IN ('Expired','Active') AND m.MemberStatus=@MemberStatus))
            AND (@OnlyActive IS NULL OR (@OnlyActive=1 AND m.MemberStatus='Active' AND (m.ExpiredAt IS NULL OR CAST(m.ExpiredAt AS date)>=CAST(GETDATE() AS date))))";
        var args = new { Keyword=string.IsNullOrWhiteSpace(filter.SearchKeyword)?null:filter.SearchKeyword.Trim(), LikeKeyword="%"+(filter.SearchKeyword?.Trim() ?? "")+"%", filter.MemberTypeId, filter.MemberStatus, filter.OnlyActive, Offset=(filter.PageIndex-1)*filter.PageSize, filter.PageSize };
        var items = (await db.QueryAsync<MemberListDto>(ListSelect+where+" ORDER BY m.RegisteredAt DESC, m.MemberId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY", args)).ToList();
        var total = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Members m"+where, args);
        return (items, total);
    }

    public async Task<MemberDetailDto?> GetDetailAsync(int id)
    {
        using var db = dbHelper.GetConnection();
        var sql = @"SELECT m.MemberId,m.MemberCode,m.FullName,mt.TypeName AS MemberTypeName,m.Email,m.Phone,m.Organization,m.RegisteredAt,m.ExpiredAt,m.MemberStatus,
            (SELECT COUNT(*) FROM dbo.LoanItems li JOIN dbo.Loans l ON l.LoanId=li.LoanId WHERE l.MemberId=m.MemberId AND li.ItemStatus='Borrowed') AS CurrentBorrowingCount,
            m.DateOfBirth,m.Gender,m.Address,m.Notes,mt.MaxActiveLoans,mt.LoanPeriodDays
            FROM dbo.Members m JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId WHERE m.MemberId=@id;
            SELECT TOP 20 l.LoanId,l.LoanCode,l.BorrowedAt,l.LoanStatus,COUNT(li.LoanItemId) AS TotalItems,
              SUM(CASE WHEN li.ItemStatus='Borrowed' THEN 1 ELSE 0 END) AS BorrowedItemsCount,
              STRING_AGG(b.Title, N', ') AS BookTitles
            FROM dbo.Loans l LEFT JOIN dbo.LoanItems li ON li.LoanId=l.LoanId
              LEFT JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId LEFT JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE l.MemberId=@id GROUP BY l.LoanId,l.LoanCode,l.BorrowedAt,l.LoanStatus ORDER BY l.BorrowedAt DESC;";
        using var multi = await db.QueryMultipleAsync(sql, new { id });
        var member = await multi.ReadFirstOrDefaultAsync<MemberDetailDto>();
        if (member != null) member.RecentLoans = (await multi.ReadAsync<MemberLoanHistoryDto>()).ToList();
        return member;
    }

    public async Task<IList<MemberDetailDto>> GetCardPrintDetailsAsync(IReadOnlyCollection<int> memberIds)
    {
        if (memberIds.Count == 0) return new List<MemberDetailDto>();

        using var db = dbHelper.GetConnection();
        var sql = @"SELECT m.MemberId, m.MemberCode, m.FullName, mt.TypeName AS MemberTypeName,
            m.Email, m.Phone, m.Organization, m.RegisteredAt, m.ExpiredAt, m.MemberStatus,
            m.DateOfBirth, m.Gender, m.Address, m.Notes, mt.MaxActiveLoans, mt.LoanPeriodDays
            FROM dbo.Members m
            INNER JOIN dbo.MemberTypes mt ON mt.MemberTypeId = m.MemberTypeId
            WHERE m.MemberId IN @MemberIds
            ORDER BY m.MemberId;";
        return (await db.QueryAsync<MemberDetailDto>(sql, new { MemberIds = memberIds.Distinct().ToArray() })).ToList();
    }

    public async Task<Member?> GetByIdAsync(int id) { using var db=dbHelper.GetConnection(); return await db.QueryFirstOrDefaultAsync<Member>("SELECT * FROM dbo.Members WHERE MemberId=@id",new{id}); }
    public async Task<Member?> GetByCodeAsync(string code) { using var db=dbHelper.GetConnection(); return await db.QueryFirstOrDefaultAsync<Member>("SELECT * FROM dbo.Members WHERE MemberCode=@code",new{code}); }
    public async Task<int?> AddAsync(Member member)
    {
        using var db = dbHelper.GetConnection();
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(IsolationLevel.Serializable);

        var exists = await db.ExecuteScalarAsync<bool>(@"
            SELECT CASE WHEN EXISTS (
                SELECT 1 FROM dbo.Members WITH (UPDLOCK, HOLDLOCK) WHERE MemberCode = @MemberCode
            ) THEN 1 ELSE 0 END;", member, transaction);
        if (exists)
        {
            transaction.Rollback();
            return null;
        }

        var id = await db.ExecuteScalarAsync<int>(@"
            INSERT dbo.Members(MemberCode,MemberTypeId,FullName,DateOfBirth,Gender,Email,Phone,Address,Organization,RegisteredAt,ExpiredAt,MemberStatus,Notes)
            VALUES(@MemberCode,@MemberTypeId,@FullName,@DateOfBirth,@Gender,@Email,@Phone,@Address,@Organization,@RegisteredAt,@ExpiredAt,@MemberStatus,@Notes);
            SELECT CAST(SCOPE_IDENTITY() AS int);", member, transaction);
        transaction.Commit();
        return id;
    }
    public async Task<int?> AddWithGeneratedCodeAsync(Member member)
    {
        using var db = dbHelper.GetConnection();
        await db.OpenAsync();
        using var transaction = db.BeginTransaction(IsolationLevel.Serializable);

        var prefix = $"DG-{member.RegisteredAt:yyyyMMdd}-";
        var lastNumber = await db.ExecuteScalarAsync<int?>(@"
            SELECT MAX(TRY_CONVERT(int, RIGHT(MemberCode, 4)))
            FROM dbo.Members WITH (UPDLOCK, HOLDLOCK)
            WHERE MemberCode LIKE @Pattern;", new { Pattern = prefix + "[0-9][0-9][0-9][0-9]" }, transaction);

        var nextNumber = (lastNumber ?? 0) + 1;
        if (nextNumber > 9999)
        {
            transaction.Rollback();
            return null;
        }

        member.MemberCode = prefix + nextNumber.ToString("D4");
        var id = await db.ExecuteScalarAsync<int>(@"
            INSERT dbo.Members(MemberCode,MemberTypeId,FullName,DateOfBirth,Gender,Email,Phone,Address,Organization,RegisteredAt,ExpiredAt,MemberStatus,Notes)
            VALUES(@MemberCode,@MemberTypeId,@FullName,@DateOfBirth,@Gender,@Email,@Phone,@Address,@Organization,@RegisteredAt,@ExpiredAt,@MemberStatus,@Notes);
            SELECT CAST(SCOPE_IDENTITY() AS int);", member, transaction);

        transaction.Commit();
        return id;
    }
    public async Task<bool> UpdateAsync(Member m) { using var db=dbHelper.GetConnection(); return await db.ExecuteAsync(@"UPDATE dbo.Members SET MemberTypeId=@MemberTypeId,FullName=@FullName,DateOfBirth=@DateOfBirth,Gender=@Gender,Email=@Email,Phone=@Phone,Address=@Address,Organization=@Organization,Notes=@Notes WHERE MemberId=@MemberId",m)>0; }
    public async Task<bool> UpdateStatusAsync(int id,string status,string? notes=null) { using var db=dbHelper.GetConnection(); return await db.ExecuteAsync("UPDATE dbo.Members SET MemberStatus=@status,Notes=COALESCE(@notes,Notes) WHERE MemberId=@id",new{id,status,notes})>0; }
    public async Task<bool> ExtendExpirationAsync(int id,DateTime? oldDate,DateTime newDate) { using var db=dbHelper.GetConnection(); return await db.ExecuteAsync("UPDATE dbo.Members SET ExpiredAt=@newDate WHERE MemberId=@id AND ((ExpiredAt IS NULL AND @oldDate IS NULL) OR ExpiredAt=@oldDate)",new{id,oldDate,newDate})>0; }
    public async Task<bool> IsCodeDuplicatedAsync(string code,int excludeId) { using var db=dbHelper.GetConnection(); return await db.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Members WHERE MemberCode=@code AND MemberId<>@excludeId) THEN 1 ELSE 0 END",new{code,excludeId}); }
    public async Task<bool> HasLoanHistoryAsync(int id) { using var db=dbHelper.GetConnection(); return await db.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Loans WHERE MemberId=@id) THEN 1 ELSE 0 END",new{id}); }
    public async Task<bool> DeleteAsync(int id) { using var db=dbHelper.GetConnection(); return await db.ExecuteAsync("DELETE FROM dbo.Members WHERE MemberId=@id",new{id})>0; }
    public async Task<int> GetCurrentBorrowingCountAsync(int id) { using var db=dbHelper.GetConnection(); return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.LoanItems li JOIN dbo.Loans l ON l.LoanId=li.LoanId WHERE l.MemberId=@id AND li.ItemStatus='Borrowed'",new{id}); }
    public async Task<MemberType?> GetMemberTypeAsync(int id) { using var db=dbHelper.GetConnection(); return await db.QueryFirstOrDefaultAsync<MemberType>("SELECT * FROM dbo.MemberTypes WHERE MemberTypeId=@id",new{id}); }
    public async Task<IList<MemberType>> GetActiveMemberTypesAsync() { using var db=dbHelper.GetConnection(); return (await db.QueryAsync<MemberType>("SELECT * FROM dbo.MemberTypes WHERE IsActive=1 ORDER BY TypeName")).ToList(); }
}
