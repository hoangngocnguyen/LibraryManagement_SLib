using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Constants;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class LoanRepository(DbHelper dbHelper) : ILoanRepository
{
    public async Task<IList<BookCopyLoanHistoryDto>> GetHistoryByBookCopyIdAsync(int bookCopyId)
    {
        using var db = dbHelper.GetConnection();
        var items = await db.QueryAsync<BookCopyLoanHistoryDto>(@"
            SELECT l.LoanId,l.LoanCode,m.MemberCode,m.FullName AS MemberName,
                   l.BorrowedAt,li.DueAt,li.ReturnedAt,li.ItemStatus,li.ReturnCondition,li.Notes
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            WHERE li.BookCopyId=@bookCopyId
            ORDER BY l.BorrowedAt DESC,l.LoanId DESC", new { bookCopyId });
        return items.ToList();
    }

    public async Task<(IList<LoanListDto> Items, int TotalCount)> SearchAsync(LoanSearchFilter filter)
    {
        using var db = dbHelper.GetConnection();
        var keyword = string.IsNullOrWhiteSpace(filter.SearchKeyword) ? null : filter.SearchKeyword.Trim();
        var like = keyword == null ? null : $"%{keyword}%";

        var where = @"
            WHERE (@keyword IS NULL OR l.LoanCode LIKE @like OR m.MemberCode LIKE @like OR m.FullName LIKE @like
               OR m.Phone LIKE @like OR EXISTS (
                   SELECT 1 FROM dbo.LoanItems pli JOIN dbo.BookCopies pbc ON pbc.BookCopyId=pli.BookCopyId
                   JOIN dbo.Books pb ON pb.BookId=pbc.BookId
                   WHERE pli.LoanId=l.LoanId AND (pb.Title LIKE @like OR pb.ISBN LIKE @like)))
              AND (@status IS NULL OR l.LoanStatus=@status)
              AND (@onlyOverdue IS NULL OR @onlyOverdue=0 OR EXISTS (
                   SELECT 1 FROM dbo.LoanItems oi WHERE oi.LoanId=l.LoanId AND oi.ItemStatus='Borrowed' AND oi.DueAt<CAST(GETDATE() AS date)))
              AND (@fromDate IS NULL OR CAST(l.BorrowedAt AS date)>=@fromDate)
              AND (@toDate IS NULL OR CAST(l.BorrowedAt AS date)<=@toDate)";

        var totalArgs = new
        {
            keyword,
            like,
            status = string.IsNullOrWhiteSpace(filter.LoanStatus) ? null : filter.LoanStatus,
            onlyOverdue = filter.OnlyOverdue,
            fromDate = filter.FromDate,
            toDate = filter.ToDate
        };

        const string select = @"
            SELECT l.LoanId,l.LoanCode,l.MemberId,m.MemberCode,m.FullName AS MemberName,m.Phone AS MemberPhone,
                   l.BorrowedAt,l.LoanStatus,
                   COUNT(li.LoanItemId) AS TotalItems,
                   SUM(CASE WHEN li.ItemStatus='Borrowed' THEN 1 ELSE 0 END) AS BorrowedItemsCount,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.LoanItems oi WHERE oi.LoanId=l.LoanId AND oi.ItemStatus='Borrowed' AND oi.DueAt<CAST(GETDATE() AS date)) THEN 1 ELSE 0 END AS bit) AS HasOverdue
            FROM dbo.Loans l
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            LEFT JOIN dbo.LoanItems li ON li.LoanId=l.LoanId
            ";

        var total = await db.ExecuteScalarAsync<int>(@"SELECT COUNT(*) FROM dbo.Loans l JOIN dbo.Members m ON m.MemberId=l.MemberId " + where,
            totalArgs);
        var pageSize = Math.Max(filter.PageSize, 1);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        filter.PageIndex = totalPages == 0 ? 1 : Math.Clamp(filter.PageIndex, 1, totalPages);
        var args = new
        {
            totalArgs.keyword,
            totalArgs.like,
            totalArgs.status,
            totalArgs.onlyOverdue,
            totalArgs.fromDate,
            totalArgs.toDate,
            offset = (filter.PageIndex - 1) * pageSize,
            pageSize
        };

        var items = (await db.QueryAsync<LoanListDto>(select + where + @"
            GROUP BY l.LoanId,l.LoanCode,l.MemberId,m.MemberCode,m.FullName,m.Phone,l.BorrowedAt,l.LoanStatus
            ORDER BY l.BorrowedAt DESC,l.LoanId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY", args)).ToList();

        return (items, total);
    }

    public async Task<LoanDetailDto?> GetDetailAsync(int loanId)
    {
        using var db = dbHelper.GetConnection();
        const string sql = @"
            SELECT l.LoanId,l.LoanCode,l.MemberId,m.MemberCode,m.FullName AS MemberName,m.Phone AS MemberPhone,
                   m.Email AS MemberEmail,mt.TypeName AS MemberTypeName,
                   l.BorrowedAt,l.LoanStatus,l.Notes,
                   RTRIM(LTRIM(CONCAT(COALESCE(e.LastName,''), ' ', COALESCE(e.FirstName,'')))) AS EmployeeName,
                   COUNT(li.LoanItemId) AS TotalItems,
                   SUM(CASE WHEN li.ItemStatus='Borrowed' THEN 1 ELSE 0 END) AS BorrowedItemsCount,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.LoanItems oi WHERE oi.LoanId=l.LoanId AND oi.ItemStatus='Borrowed' AND oi.DueAt<CAST(GETDATE() AS date)) THEN 1 ELSE 0 END AS bit) AS HasOverdue
            FROM dbo.Loans l
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            LEFT JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId
            LEFT JOIN dbo.Employees e ON e.EmployeeId=l.EmployeeId
            LEFT JOIN dbo.LoanItems li ON li.LoanId=l.LoanId
            WHERE l.LoanId=@loanId
            GROUP BY l.LoanId,l.LoanCode,l.MemberId,m.MemberCode,m.FullName,m.Phone,m.Email,mt.TypeName,
                     l.BorrowedAt,l.LoanStatus,l.Notes,e.LastName,e.FirstName;

            SELECT li.LoanItemId,li.BookCopyId,bc.Barcode,b.Title AS BookTitle,b.CoverImagePath,
                   COALESCE(li.BorrowCondition,bc.CopyCondition) AS CopyCondition,li.BorrowCondition,
                   (SELECT TOP (1) a.AuthorName
                    FROM dbo.BookAuthors ba
                    JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId
                    WHERE ba.BookId=b.BookId
                    ORDER BY ba.AuthorOrder,ba.AuthorId) AS PrimaryAuthor,
                   li.DueAt,
                   li.ReturnedAt,li.ItemStatus,li.ReturnCondition,li.Notes,
                   (SELECT COUNT(*) FROM dbo.LoanItemRenewals r WHERE r.LoanItemId=li.LoanItemId) AS RenewalCount,
                   mt.MaxRenewals,mt.RenewalDays
            FROM dbo.LoanItems li
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId
            WHERE li.LoanId=@loanId
            ORDER BY li.LoanItemId;

            SELECT r.LoanItemId,r.RenewedAt,r.PreviousDueAt,r.NewDueAt,
                   RTRIM(LTRIM(CONCAT(COALESCE(e.LastName,''),' ',COALESCE(e.FirstName,'')))) AS EmployeeName
            FROM dbo.LoanItemRenewals r
            LEFT JOIN dbo.Employees e ON e.EmployeeId=r.EmployeeId
            JOIN dbo.LoanItems li ON li.LoanItemId=r.LoanItemId
            WHERE li.LoanId=@loanId
            ORDER BY r.RenewedAt DESC;";

        using var multi = await db.QueryMultipleAsync(sql, new { loanId });
        var detail = await multi.ReadFirstOrDefaultAsync<LoanDetailDto>();
        if (detail != null)
        {
            detail.Items = (await multi.ReadAsync<LoanItemDetailDto>()).ToList();
            var history = (await multi.ReadAsync<LoanRenewalHistoryDto>()).ToList();
            var byItem = history.GroupBy(x => x.LoanItemId).ToDictionary(x => x.Key, x => x.ToList());
            foreach (var item in detail.Items)
                if (byItem.TryGetValue(item.LoanItemId, out var rows)) item.RenewalHistory = rows;
        }
        return detail;
    }

    public async Task<Loan?> GetByIdAsync(int loanId)
    {
        using var db = dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<Loan>("SELECT * FROM dbo.Loans WHERE LoanId=@loanId", new { loanId });
    }

    public async Task<LoanItem?> GetItemByIdAsync(int loanItemId)
    {
        using var db = dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<LoanItem>("SELECT * FROM dbo.LoanItems WHERE LoanItemId=@loanItemId", new { loanItemId });
    }

    public async Task<int> GetRenewalCountAsync(int loanItemId)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.LoanItemRenewals WHERE LoanItemId=@loanItemId", new { loanItemId });
    }

    public async Task<int> GetActiveLoanItemCountByMemberIdAsync(int memberId)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.LoanItems li JOIN dbo.Loans l ON l.LoanId=li.LoanId WHERE l.MemberId=@memberId AND li.ItemStatus='Borrowed'", new { memberId });
    }

    public async Task<bool> HasOverdueItemsAsync(int memberId)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<bool>(@"SELECT CASE WHEN EXISTS(
            SELECT 1 FROM dbo.LoanItems li JOIN dbo.Loans l ON l.LoanId=li.LoanId
            WHERE l.MemberId=@memberId AND li.ItemStatus='Borrowed' AND li.DueAt<CAST(GETDATE() AS date)) THEN 1 ELSE 0 END", new { memberId });
    }

    public async Task<int> CreateLoanAsync(Loan loan, List<LoanItem> items)
    {
        using var db = dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            var loanId = await db.ExecuteScalarAsync<int>(@"
                INSERT dbo.Loans(LoanCode,MemberId,EmployeeId,BorrowedAt,LoanStatus,Notes)
                VALUES(@LoanCode,@MemberId,@EmployeeId,@BorrowedAt,@LoanStatus,@Notes);
                SELECT CAST(SCOPE_IDENTITY() AS int);", loan, tx);

            foreach (var item in items)
            {
                await db.ExecuteAsync(@"
                    INSERT dbo.LoanItems(LoanId,BookCopyId,BorrowCondition,DueAt,ItemStatus,Notes)
                    VALUES(@loanId,@BookCopyId,@BorrowCondition,@DueAt,'Borrowed',NULL);",
                    new { loanId, item.BookCopyId, item.BorrowCondition, item.DueAt }, tx);
                var rows = await db.ExecuteAsync(
                "UPDATE dbo.BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId = @BookCopyId AND CopyStatus = 'Available'",
                item, tx);

                if (rows == 0)
                    throw new InvalidOperationException($"Bản sao sách (ID: {item.BookCopyId}) không còn sẵn sàng để cho mượn.");
            }
            tx.Commit();
            return loanId;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> ReturnItemAsync(int loanItemId, DateTime returnDate, string status, string? returnCondition, string? notes)
    {
        using var db = dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            var row = await db.QueryFirstOrDefaultAsync<ReturnLoanRow>(@"
                SELECT li.LoanId,li.BookCopyId,COALESCE(li.BorrowCondition,bc.CopyCondition) AS CopyCondition
                FROM dbo.LoanItems li WITH (UPDLOCK, ROWLOCK)
                JOIN dbo.BookCopies bc WITH (UPDLOCK, ROWLOCK) ON bc.BookCopyId=li.BookCopyId
                WHERE li.LoanItemId=@loanItemId AND li.ItemStatus='Borrowed';",
                new { loanItemId }, tx);
            if (row == null) { tx.Rollback(); return false; }

            if (status != DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST &&
                (!IsValidReturnCondition(returnCondition) || ReturnConditionRank(row.CopyCondition) < 0 ||
                 ReturnConditionRank(returnCondition!) < ReturnConditionRank(row.CopyCondition)))
                throw new InvalidOperationException("Tình trạng khi trả không được tốt hơn tình trạng của bản sao lúc cho mượn.");

            await db.ExecuteAsync(@"
                UPDATE dbo.LoanItems SET ReturnedAt=@returnDate,ItemStatus=@status,ReturnCondition=@returnCondition,Notes=@notes
                WHERE LoanItemId=@loanItemId AND ItemStatus='Borrowed';",
                new { loanItemId, returnDate, status, returnCondition, notes }, tx);

            await db.ExecuteAsync(@"
                UPDATE dbo.BookCopies SET CopyStatus=CASE WHEN @status='Lost' THEN 'Lost' ELSE 'Available' END,
                    CopyCondition=CASE WHEN @status=@lostStatus THEN CopyCondition ELSE @returnCondition END
                WHERE BookCopyId=@BookCopyId AND IsActive=1;",
                new { row.BookCopyId, status, returnCondition, lostStatus = DatabaseConstant.LOANITEMS_ITEMSTATUS_LOST }, tx);

            await db.ExecuteAsync(@"
                UPDATE dbo.Loans SET LoanStatus='Completed'
                WHERE LoanId=@loanId AND NOT EXISTS (
                    SELECT 1 FROM dbo.LoanItems WHERE LoanId=@loanId AND ItemStatus='Borrowed');",
                new { loanId = row.LoanId }, tx);

            tx.Commit();
            return true;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateLoanStatusAsync(int loanId, string status)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteAsync("UPDATE dbo.Loans SET LoanStatus=@status WHERE LoanId=@loanId", new { loanId, status }) > 0;
    }

    public async Task<DateTime?> RenewItemAsync(int loanItemId, int? employeeId, int renewalDays, int maxRenewals, DateTime today)
    {
        using var db = dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            var current = await db.QueryFirstOrDefaultAsync<RenewalRow>(@"
                SELECT li.DueAt,li.ItemStatus
                FROM dbo.LoanItems li WITH (UPDLOCK,ROWLOCK)
                WHERE li.LoanItemId=@loanItemId;", new { loanItemId }, tx);
            if (current == null || current.ItemStatus != DatabaseConstant.LOANITEMS_ITEMSTATUS_BORROWED || current.DueAt.Date < today.Date)
            {
                tx.Rollback();
                return null;
            }

            var count = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.LoanItemRenewals WITH (UPDLOCK,HOLDLOCK) WHERE LoanItemId=@loanItemId", new { loanItemId }, tx);
            if (count >= maxRenewals)
            {
                tx.Rollback();
                return null;
            }

            var nextDue = current.DueAt.Date.AddDays(renewalDays);
            await db.ExecuteAsync(@"
                INSERT dbo.LoanItemRenewals(LoanItemId,EmployeeId,RenewedAt,PreviousDueAt,NewDueAt)
                VALUES(@loanItemId,@employeeId,SYSDATETIME(),@previousDue,@nextDue);
                UPDATE dbo.LoanItems SET DueAt=@nextDue WHERE LoanItemId=@loanItemId AND ItemStatus='Borrowed';",
                new { loanItemId, employeeId, previousDue = current.DueAt, nextDue }, tx);
            tx.Commit();
            return nextDue;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private sealed class RenewalRow
    {
        public DateTime DueAt { get; set; }
        public string ItemStatus { get; set; } = string.Empty;
    }

    public async Task<LoanItemDetailDto?> FindActiveItemByBarcodeAsync(string barcode)
    {
        using var db = dbHelper.GetConnection();
        return await db.QueryFirstOrDefaultAsync<LoanItemDetailDto>(@"
            SELECT li.LoanItemId,li.BookCopyId,bc.Barcode,b.Title AS BookTitle,b.CoverImagePath,
                   COALESCE(li.BorrowCondition,bc.CopyCondition) AS CopyCondition,li.BorrowCondition,li.DueAt,
                   li.ReturnedAt,li.ItemStatus,li.ReturnCondition,li.Notes,l.LoanCode,l.BorrowedAt,
                   m.MemberCode,m.FullName AS MemberName,
                   (SELECT COUNT(*) FROM dbo.LoanItemRenewals r WHERE r.LoanItemId=li.LoanItemId) AS RenewalCount,
                   mt.MaxRenewals,mt.RenewalDays
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE bc.Barcode=@barcode AND li.ItemStatus='Borrowed'", new { barcode });
    }

    public async Task<PagedResult<ActiveReturnItemDto>> GetActiveReturnItemsAsync(string? searchKeyword, string? sortBy, string? sortDirection, int pageIndex = 1, int pageSize = 10)
    {
        using var db = dbHelper.GetConnection();
        var keyword = string.IsNullOrWhiteSpace(searchKeyword) ? null : searchKeyword.Trim();
        var like = keyword == null ? null : $"%{keyword}%";
        var normalizedSortBy = sortBy?.ToLowerInvariant() switch
        {
            "barcode" => "barcode",
            "booktitle" => "bookTitle",
            "membername" => "memberName",
            "loancode" => "loanCode",
            "dueat" => "dueAt",
            _ => "dueAt"
        };
        var orderColumn = normalizedSortBy switch
        {
            "barcode" => "bc.Barcode",
            "bookTitle" => "b.Title",
            "memberName" => "m.FullName",
            "loanCode" => "l.LoanCode",
            _ => "li.DueAt"
        };
        var direction = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
        const string fromWhere = @"
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.MemberTypes mt ON mt.MemberTypeId=m.MemberTypeId
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE li.ItemStatus='Borrowed'
              AND (@keyword IS NULL OR bc.Barcode LIKE @like OR b.Title LIKE @like OR b.ISBN LIKE @like
                   OR m.MemberCode LIKE @like OR m.FullName LIKE @like OR l.LoanCode LIKE @like)";
        var args = new { keyword, like };
        var totalCount = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) " + fromWhere, args);
        pageSize = pageSize is 10 or 20 or 50 ? pageSize : 10;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        pageIndex = totalPages == 0 ? 1 : Math.Clamp(pageIndex, 1, totalPages);
        var offset = (pageIndex - 1) * pageSize;
        var today = DateTime.Today;
        var sql = $@"
            SELECT li.LoanItemId,l.LoanId,l.LoanCode,bc.Barcode,b.Title AS BookTitle,
                   COALESCE(li.BorrowCondition,bc.CopyCondition) AS CopyCondition,
                   COALESCE(li.BorrowCondition,bc.CopyCondition) AS BorrowCondition,
                   m.MemberCode,m.FullName AS MemberName,l.BorrowedAt,li.DueAt,mt.MaxRenewals,mt.RenewalDays,
                   (SELECT COUNT(*) FROM dbo.LoanItemRenewals r WHERE r.LoanItemId=li.LoanItemId) AS RenewalCount
            " + fromWhere + @"
            ORDER BY CASE WHEN @sortBy='dueAt' AND li.DueAt<@today THEN 0 ELSE 1 END,
                     " + orderColumn + " " + direction + @", li.LoanItemId
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";
        var items = await db.QueryAsync<ActiveReturnItemDto>(sql, new { keyword, like, sortBy = normalizedSortBy, offset, pageSize, today });
        return new PagedResult<ActiveReturnItemDto> { Items = items.ToList(), TotalCount = totalCount, PageIndex = pageIndex, PageSize = pageSize };
    }

    public async Task<PagedResult<RecentReturnDto>> GetRecentReturnsAsync(int pageIndex = 1, int pageSize = 10, string? searchKeyword = null)
    {
        using var db = dbHelper.GetConnection();
        var keyword = string.IsNullOrWhiteSpace(searchKeyword) ? null : searchKeyword.Trim();
        var like = keyword == null ? null : $"%{keyword}%";
        const string fromAndWhere = @"
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE li.ItemStatus IN ('Returned','Lost')
              AND (@keyword IS NULL OR bc.Barcode LIKE @like OR b.Title LIKE @like OR b.ISBN LIKE @like OR m.MemberCode LIKE @like OR m.FullName LIKE @like)";

        var totalCount = await db.ExecuteScalarAsync<int>("SELECT COUNT(*) " + fromAndWhere, new { keyword, like });
        pageSize = Math.Clamp(pageSize, 1, 100);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        pageIndex = totalPages == 0 ? 1 : Math.Clamp(pageIndex, 1, totalPages);
        var offset = (pageIndex - 1) * pageSize;
        var items = await db.QueryAsync<RecentReturnDto>(@"
            SELECT li.LoanItemId,l.LoanId,l.LoanCode,bc.Barcode,b.Title AS BookTitle,b.CoverImagePath,
                   m.MemberId,m.MemberCode,m.FullName AS MemberName,l.BorrowedAt,li.DueAt,li.ReturnedAt,
                   li.ItemStatus,li.ReturnCondition,li.Notes " + fromAndWhere + @"
            ORDER BY li.ReturnedAt DESC,li.LoanItemId DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY", new { keyword, like, offset, pageSize });

        return new PagedResult<RecentReturnDto>
        {
            Items = items.ToList(),
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<IList<AvailableBookCopyDto>> SearchAvailableCopiesAsync(string? keyword, int limit = 20)
    {
        using var db = dbHelper.GetConnection();
        var like = string.IsNullOrWhiteSpace(keyword) ? null : $"%{keyword.Trim()}%";
        var items = await db.QueryAsync<AvailableBookCopyDto>(@"
            SELECT TOP (@limit) bc.BookCopyId,bc.BookId,bc.Barcode,b.Title,b.ISBN,
                   COALESCE(STUFF((SELECT DISTINCT ', '+a.AuthorName FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,''),'') AS AuthorsSummary,
                   b.CoverImagePath,l.LocationName,bc.CopyCondition
            FROM dbo.BookCopies bc
            JOIN dbo.Books b ON b.BookId=bc.BookId
            LEFT JOIN dbo.Locations l ON l.LocationId=bc.LocationId
            WHERE bc.IsActive=1 AND bc.CopyStatus='Available' AND bc.CopyCondition<> 'Damaged'
              AND b.IsActive=1
              AND (@like IS NULL OR bc.Barcode LIKE @like OR b.Title LIKE @like OR b.ISBN LIKE @like
                   OR EXISTS (SELECT 1 FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId
                              WHERE ba.BookId=b.BookId AND a.AuthorName LIKE @like))
            ORDER BY b.Title,bc.Barcode", new { like, limit });
        return items.ToList();
    }

    public async Task<IList<AvailableBookCopyDto>> GetCopySelectionByIdsAsync(IEnumerable<int> bookCopyIds)
    {
        var ids = bookCopyIds.Where(id => id > 0).Distinct().ToArray();
        if (ids.Length == 0) return new List<AvailableBookCopyDto>();

        using var db = dbHelper.GetConnection();
        var items = await db.QueryAsync<AvailableBookCopyDto>(@"
            SELECT bc.BookCopyId,bc.BookId,bc.Barcode,b.Title,b.ISBN,
                   COALESCE(STUFF((SELECT DISTINCT ', '+a.AuthorName FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,''),'') AS AuthorsSummary,
                   b.CoverImagePath,l.LocationName,bc.CopyCondition
            FROM dbo.BookCopies bc
            JOIN dbo.Books b ON b.BookId=bc.BookId
            LEFT JOIN dbo.Locations l ON l.LocationId=bc.LocationId
            WHERE bc.IsActive=1 AND bc.BookCopyId IN @ids
            ORDER BY b.Title,bc.Barcode", new { ids });
        return items.ToList();
    }

    public async Task<bool> HasActiveLoanForBookAsync(int memberId, int bookId)
    {
        using var db = dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<bool>(@"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.LoanItems li
                JOIN dbo.Loans l ON l.LoanId = li.LoanId
                JOIN dbo.BookCopies bc ON bc.BookCopyId = li.BookCopyId
                WHERE l.MemberId = @memberId
                  AND bc.BookId = @bookId
                  AND li.ItemStatus = 'Borrowed'
            ) THEN 1 ELSE 0 END", new { memberId, bookId });
    }

    private class ReturnLoanRow
    {
        public int LoanId { get; set; }
        public int BookCopyId { get; set; }
        public string? CopyCondition { get; set; }
    }

    private static bool IsValidReturnCondition(string? condition) => ReturnConditionRank(condition) >= 0;

    private static int ReturnConditionRank(string? condition) => condition switch
    {
        DatabaseConstant.BOOKCOPIES_COPYCONDITION_NEW => 0,
        DatabaseConstant.BOOKCOPIES_COPYCONDITION_GOOD => 1,
        DatabaseConstant.BOOKCOPIES_COPYCONDITION_FAIR => 2,
        DatabaseConstant.BOOKCOPIES_COPYCONDITION_DAMAGED => 3,
        _ => -1
    };
}
