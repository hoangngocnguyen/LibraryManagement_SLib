using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class BookCopyRepository(DbHelper dbHelper) : IBookCopyRepository
{
    private readonly DbHelper _dbHelper = dbHelper;

    private const string Select = @"
        SELECT cp.BookCopyId, cp.BookId, cp.BatchId, ab.BatchCode, cp.Barcode, cp.LocationId, loc.LocationName,
               cp.AcquisitionDate, cp.AcquisitionPrice, cp.CopyCondition, cp.CopyStatus, cp.Notes
        FROM dbo.BookCopies cp
        LEFT JOIN dbo.Locations loc ON loc.LocationId = cp.LocationId
        LEFT JOIN dbo.AcquisitionBatches ab ON ab.BatchId = cp.BatchId";

    public async Task<IList<BookCopyItemDto>> GetByBookIdAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        return (await c.QueryAsync<BookCopyItemDto>(
            Select + " WHERE cp.BookId = @bookId AND cp.IsActive = 1 ORDER BY cp.BookCopyId DESC",
            new { bookId })).ToList();
    }

    public async Task<IList<BookCopyItemDto>> GetByIdsAsync(int bookId, IEnumerable<int> copyIds)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return new List<BookCopyItemDto>();
        using var c = _dbHelper.GetConnection();
        return (await c.QueryAsync<BookCopyItemDto>(
            Select + " WHERE cp.BookId = @bookId AND cp.IsActive = 1 AND cp.BookCopyId IN @ids ORDER BY cp.BookCopyId ASC",
            new { bookId, ids })).ToList();
    }

    public async Task<BookCopy?> GetByIdAsync(int bookCopyId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.QueryFirstOrDefaultAsync<BookCopy>(
            "SELECT * FROM dbo.BookCopies WHERE BookCopyId = @bookCopyId AND IsActive = 1",
            new { bookCopyId });
    }

    public async Task<BookCopyItemDto?> GetByBarcodeAsync(string barcode)
    {
        using var c = _dbHelper.GetConnection();
        return await c.QueryFirstOrDefaultAsync<BookCopyItemDto>(
            Select + " WHERE cp.Barcode = @barcode AND cp.IsActive = 1",
            new { barcode });
    }

    public async Task<int> GetNextBarcodeSequenceAsync(int year)
    {
        using var c = _dbHelper.GetConnection();
        var prefix = $"{year}%";
        var maxSeq = await c.ExecuteScalarAsync<int>(@"
            SELECT COALESCE(MAX(TRY_CAST(RIGHT(Barcode, 6) AS INT)), 0)
            FROM dbo.BookCopies
            WHERE Barcode LIKE @prefix AND LEN(Barcode) = 10 AND TRY_CAST(RIGHT(Barcode, 6) AS INT) IS NOT NULL",
            new { prefix });
        return maxSeq + 1;
    }

    public async Task<int> AddAsync(BookCopy copy)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<int>(@"
            INSERT dbo.BookCopies(BookId, Barcode, BatchId, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, CopyStatus, Notes, IsActive)
            VALUES(@BookId, @Barcode, @BatchId, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @CopyStatus, @Notes, 1);
            SELECT CAST(SCOPE_IDENTITY() AS int);", copy);
    }

    public async Task<IList<int>> AddBatchAsync(IEnumerable<BookCopy> copies)
    {
        var rows = copies.ToList();
        var ids = new List<int>(rows.Count);
        if (rows.Count == 0) return ids;

        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT dbo.BookCopies(BookId, Barcode, BatchId, LocationId, AcquisitionDate, AcquisitionPrice, CopyCondition, CopyStatus, Notes, IsActive)
                VALUES(@BookId, @Barcode, @BatchId, @LocationId, @AcquisitionDate, @AcquisitionPrice, @CopyCondition, @CopyStatus, @Notes, 1);
                SELECT CAST(SCOPE_IDENTITY() AS int);";
            foreach (var row in rows)
            {
                var id = await c.ExecuteScalarAsync<int>(sql, row, tx);
                ids.Add(id);
            }
            tx.Commit();
            return ids;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(BookCopy copy)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(@"
            UPDATE dbo.BookCopies
            SET LocationId = @LocationId,
                CopyCondition = @CopyCondition,
                CopyStatus = @CopyStatus,
                Notes = @Notes
            WHERE BookCopyId = @BookCopyId
              AND BookId = @BookId
              AND IsActive = 1", copy) > 0;
    }

    public async Task<bool> UpdateStatusAsync(int bookCopyId, string status, string? condition = null)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(@"
            UPDATE dbo.BookCopies
            SET CopyStatus = @status, CopyCondition = COALESCE(@condition, CopyCondition)
            WHERE BookCopyId = @bookCopyId AND IsActive = 1",
            new { bookCopyId, status, condition }) > 0;
    }

    public async Task<bool> BulkUpdateLocationAsync(int bookId, IEnumerable<int> copyIds, int? locationId)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return false;
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(@"
            UPDATE dbo.BookCopies
            SET LocationId = @locationId
            WHERE BookId = @bookId AND IsActive = 1 AND BookCopyId IN @ids",
            new { bookId, ids, locationId }) > 0;
    }

    public async Task<bool> BulkUpdateStateAsync(int bookId, IEnumerable<int> copyIds, string? copyCondition, string? copyStatus)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return false;
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(@"
            UPDATE dbo.BookCopies
            SET CopyCondition = COALESCE(@copyCondition, CopyCondition),
                CopyStatus = COALESCE(@copyStatus, CopyStatus)
            WHERE BookId = @bookId AND IsActive = 1 AND BookCopyId IN @ids",
            new { bookId, ids, copyCondition, copyStatus }) > 0;
    }

    public async Task<bool> DeleteAsync(int bookCopyId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync("UPDATE dbo.BookCopies SET IsActive = 0 WHERE BookCopyId = @bookCopyId", new { bookCopyId }) > 0;
    }

    public async Task<int> SoftDeleteBatchAsync(int bookId, IEnumerable<int> copyIds)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return 0;
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(@"
            UPDATE dbo.BookCopies
            SET IsActive = 0
            WHERE BookId = @bookId AND IsActive = 1 AND BookCopyId IN @ids",
            new { bookId, ids });
    }

    public async Task<bool> IsInUseAsync(int bookCopyId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.LoanItems WHERE BookCopyId = @bookCopyId) THEN 1 ELSE 0 END",
            new { bookCopyId });
    }

    public async Task<IList<string>> GetInUseBarcodesAsync(IEnumerable<int> copyIds)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return new List<string>();
        using var c = _dbHelper.GetConnection();
        return (await c.QueryAsync<string>(@"
            SELECT DISTINCT cp.Barcode
            FROM dbo.BookCopies cp
            WHERE cp.BookCopyId IN @ids
              AND (cp.CopyStatus = 'OnLoan' OR EXISTS (SELECT 1 FROM dbo.LoanItems li WHERE li.BookCopyId = cp.BookCopyId))",
            new { ids })).ToList();
    }

    public async Task<IList<string>> GetLockedStatusBarcodesAsync(IEnumerable<int> copyIds)
    {
        var ids = copyIds.Distinct().ToList();
        if (ids.Count == 0) return new List<string>();
        using var c = _dbHelper.GetConnection();
        return (await c.QueryAsync<string>(@"
            SELECT Barcode
            FROM dbo.BookCopies
            WHERE BookCopyId IN @ids AND CopyStatus IN ('OnLoan', 'Reserved', 'Lost')",
            new { ids })).ToList();
    }

    public async Task<bool> IsBarcodeDuplicatedAsync(string barcode, int excludeId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE Barcode = @barcode AND BookCopyId <> @excludeId) THEN 1 ELSE 0 END",
            new { barcode, excludeId });
    }

    public async Task<bool> IsOnLoanAsync(int bookCopyId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE BookCopyId = @bookCopyId AND CopyStatus = 'OnLoan') THEN 1 ELSE 0 END",
            new { bookCopyId });
    }
}
