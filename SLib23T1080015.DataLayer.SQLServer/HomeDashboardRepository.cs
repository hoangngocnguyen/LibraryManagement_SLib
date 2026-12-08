using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.DataLayer.SQLServer;

public class HomeDashboardRepository(DbHelper dbHelper) : IHomeDashboardRepository
{
    public async Task<HomeDashboardDto> GetDashboardAsync()
    {
        using var db = dbHelper.GetConnection();
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM dbo.Loans l WHERE l.LoanStatus='Active') AS ActiveLoanCount,
                (SELECT COUNT(*) FROM dbo.LoanItems li
                 WHERE li.ItemStatus='Borrowed' AND li.DueAt<CAST(GETDATE() AS date)) AS OverdueItemCount,
                (SELECT COUNT(*) FROM dbo.BookCopies bc
                 JOIN dbo.Books b ON b.BookId=bc.BookId
                 WHERE bc.IsActive=1 AND bc.CopyStatus='Available' AND bc.CopyCondition<>'Damaged'
                   AND b.IsActive=1) AS AvailableCopyCount,
                (SELECT COUNT(*) FROM dbo.LoanItems li
                 WHERE li.ItemStatus='Returned'
                   AND li.ReturnedAt>=CAST(GETDATE() AS date)
                   AND li.ReturnedAt<DATEADD(day,1,CAST(GETDATE() AS date))) AS ReturnedTodayCount,
                (SELECT COUNT(*) FROM dbo.LoanItems li
                 WHERE li.ItemStatus='Borrowed'
                   AND li.DueAt>=CAST(GETDATE() AS date)
                   AND li.DueAt<DATEADD(day,4,CAST(GETDATE() AS date))) AS DueSoonItemCount;

            SELECT TOP (5) l.LoanId,l.LoanCode,m.MemberCode,m.FullName AS MemberName,
                   b.Title AS BookTitle,bc.Barcode,li.DueAt
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE li.ItemStatus='Borrowed' AND li.DueAt<CAST(GETDATE() AS date)
            ORDER BY li.DueAt, l.LoanId;

            SELECT TOP (5) l.LoanId,l.LoanCode,m.MemberCode,m.FullName AS MemberName,
                   b.Title AS BookTitle,bc.Barcode,li.DueAt
            FROM dbo.LoanItems li
            JOIN dbo.Loans l ON l.LoanId=li.LoanId
            JOIN dbo.Members m ON m.MemberId=l.MemberId
            JOIN dbo.BookCopies bc ON bc.BookCopyId=li.BookCopyId
            JOIN dbo.Books b ON b.BookId=bc.BookId
            WHERE li.ItemStatus='Borrowed'
              AND li.DueAt>=CAST(GETDATE() AS date)
              AND li.DueAt<DATEADD(day,4,CAST(GETDATE() AS date))
            ORDER BY li.DueAt, l.LoanId;";

        using var results = await db.QueryMultipleAsync(sql);
        var dashboard = await results.ReadSingleAsync<HomeDashboardDto>();
        dashboard.OverdueItems = (await results.ReadAsync<HomeDashboardLoanItemDto>()).ToList();
        dashboard.DueSoonItems = (await results.ReadAsync<HomeDashboardLoanItemDto>()).ToList();
        return dashboard;
    }
}
