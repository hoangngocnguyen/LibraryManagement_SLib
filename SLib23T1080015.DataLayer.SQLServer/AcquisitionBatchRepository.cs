using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class AcquisitionBatchRepository(DbHelper dbHelper) : IAcquisitionBatchRepository
{
    private readonly DbHelper _dbHelper = dbHelper;

    public async Task<IList<AcquisitionBatchDto>> GetByBookIdAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        const string sql = @"
            SELECT ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                   bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes,
                   COUNT(CASE WHEN cp.IsActive = 1 THEN 1 END) AS ActiveCopyCount
            FROM dbo.AcquisitionBatchItems bi
            JOIN dbo.AcquisitionBatches ab ON ab.BatchId = bi.BatchId
            LEFT JOIN dbo.BookCopies cp ON cp.BatchItemId = bi.BatchItemId
            WHERE bi.BookId = @bookId
            GROUP BY ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                     bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes
            ORDER BY ab.AcquisitionDate DESC, ab.BatchId DESC";
        return (await c.QueryAsync<AcquisitionBatchDto>(sql, new { bookId })).ToList();
    }

    public async Task<AcquisitionBatchDto?> GetByIdAsync(int batchId, int bookId)
    {
        using var c = _dbHelper.GetConnection();
        const string sql = @"
            SELECT ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                   bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes,
                   COUNT(CASE WHEN cp.IsActive = 1 THEN 1 END) AS ActiveCopyCount
            FROM dbo.AcquisitionBatchItems bi
            JOIN dbo.AcquisitionBatches ab ON ab.BatchId = bi.BatchId
            LEFT JOIN dbo.BookCopies cp ON cp.BatchItemId = bi.BatchItemId
            WHERE ab.BatchId = @batchId AND bi.BookId = @bookId
            GROUP BY ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                     bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes";
        return await c.QueryFirstOrDefaultAsync<AcquisitionBatchDto>(sql, new { batchId, bookId });
    }

    public async Task<IList<int>> CreateWithCopiesAsync(AcquisitionBatch batch, IEnumerable<BookCopy> copies)
    {
        var rows = copies.ToList();
        if (rows.Count == 0) return new List<int>();
        var item = new AcquisitionBatchItem
        {
            BookId = rows[0].BookId,
            Quantity = rows.Count,
            UnitPrice = rows[0].AcquisitionPrice
        };
        foreach (var row in rows)
            if (row.BookId != item.BookId) throw new InvalidOperationException("A legacy batch can contain only one title.");
        var result = await CreateInvoiceAsync(batch, [(item, (IList<BookCopy>)rows)]);
        return result.CopyIds;
    }

    public async Task<(int BatchId, string BatchCode, IList<int> CopyIds)> CreateInvoiceAsync(AcquisitionBatch batch, IEnumerable<(AcquisitionBatchItem Item, IList<BookCopy> Copies)> lines)
    {
        var rows = lines.ToList();
        if (rows.Count == 0 || rows.Any(x => x.Copies.Count == 0)) throw new InvalidOperationException("Invoice must contain at least one non-empty line.");
        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            var day = batch.AcquisitionDate.ToString("yyyyMMdd");
            var resource = $"AcquisitionBatchCode_{day}";
            var lockResult = await c.ExecuteScalarAsync<int>(@"
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                SELECT @result;", new { Resource = resource }, tx);
            if (lockResult < 0) throw new InvalidOperationException("Không thể cấp mã phiếu nhập trong thời gian cho phép.");

            var prefix = $"PN-{day}-";
            var sequence = await c.ExecuteScalarAsync<int>(@"
                SELECT COALESCE(MAX(TRY_CONVERT(INT, RIGHT(BatchCode, 3))), 0) + 1
                FROM dbo.AcquisitionBatches WITH (UPDLOCK, HOLDLOCK)
                WHERE BatchCode LIKE @Pattern AND LEN(BatchCode) = LEN(@Prefix) + 3",
                new { Pattern = prefix + "%", Prefix = prefix }, tx);
            if (sequence > 999) throw new InvalidOperationException("Đã hết số thứ tự phiếu nhập trong ngày.");
            batch.BatchCode = $"{prefix}{sequence:D3}";

            var barcodeYear = DateTime.Today.Year;
            var barcodeLock = await c.ExecuteScalarAsync<int>(@"
                DECLARE @result int;
                EXEC @result = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                SELECT @result;", new { Resource = $"BookCopyBarcode_{barcodeYear}" }, tx);
            if (barcodeLock < 0) throw new InvalidOperationException("Không thể cấp mã vạch trong thời gian cho phép.");
            var nextBarcode = await c.ExecuteScalarAsync<int>(@"
                SELECT COALESCE(MAX(TRY_CAST(RIGHT(Barcode, 6) AS INT)), 0) + 1
                FROM dbo.BookCopies WITH (UPDLOCK, HOLDLOCK)
                WHERE Barcode LIKE @Prefix AND LEN(Barcode) = 10
                  AND TRY_CAST(RIGHT(Barcode, 6) AS INT) IS NOT NULL",
                new { Prefix = $"{barcodeYear}%" }, tx);

            var batchId = await c.ExecuteScalarAsync<int>(@"
                INSERT dbo.AcquisitionBatches(BatchCode, AcquisitionDate, SupplierName, Notes)
                VALUES(@BatchCode, @AcquisitionDate, @SupplierName, @Notes);
                SELECT CAST(SCOPE_IDENTITY() AS int);", batch, tx);

            var ids = new List<int>();
            foreach (var (item, copies) in rows)
            {
                item.BatchId = batchId;
                var itemId = await c.ExecuteScalarAsync<int>(@"
                    INSERT dbo.AcquisitionBatchItems(BatchId, BookId, UnitPrice, Quantity)
                    VALUES(@BatchId, @BookId, @UnitPrice, @Quantity);
                    SELECT CAST(SCOPE_IDENTITY() AS int);", item, tx);
                foreach (var copy in copies)
                {
                    copy.Barcode = $"{barcodeYear}{nextBarcode++:D6}";
                    copy.BatchId = batchId;
                    copy.BatchItemId = itemId;
                    copy.AcquisitionDate = batch.AcquisitionDate;
                    copy.AcquisitionPrice = item.UnitPrice;
                    var copyId = await c.ExecuteScalarAsync<int>(@"
                        INSERT dbo.BookCopies
                            (BookId, Barcode, BatchId, BatchItemId, LocationId, AcquisitionDate, AcquisitionPrice,
                             CopyCondition, CopyStatus, Notes, IsActive)
                        VALUES
                            (@BookId, @Barcode, @BatchId, @BatchItemId, @LocationId, @AcquisitionDate, @AcquisitionPrice,
                             @CopyCondition, @CopyStatus, @Notes, 1);
                        SELECT CAST(SCOPE_IDENTITY() AS int);", copy, tx);
                    ids.Add(copyId);
                }
            }
            tx.Commit();
            return (batchId, batch.BatchCode, ids);
        }
        catch { tx.Rollback(); throw; }
    }

    public async Task<bool> UpdateAndSyncCopiesAsync(UpdateAcquisitionBatchDto dto)
    {
        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        try
        {
            var exists = await c.ExecuteScalarAsync<int>(@"
                SELECT COUNT(1) FROM dbo.AcquisitionBatchItems WHERE BatchId = @BatchId AND BookId = @BookId", dto, tx);
            if (exists == 0) { tx.Rollback(); return false; }
            await c.ExecuteAsync(@"
                UPDATE dbo.AcquisitionBatches
                SET AcquisitionDate = @AcquisitionDate, SupplierName = @SupplierName, Notes = @Notes
                WHERE BatchId = @BatchId", dto, tx);
            await c.ExecuteAsync(@"
                UPDATE dbo.AcquisitionBatchItems SET UnitPrice = @UnitPrice
                WHERE BatchId = @BatchId AND BookId = @BookId", dto, tx);
            await c.ExecuteAsync(@"
                UPDATE dbo.BookCopies SET AcquisitionPrice = @UnitPrice
                WHERE BatchId = @BatchId AND BookId = @BookId AND IsActive = 1", dto, tx);
            await c.ExecuteAsync(@"
                UPDATE dbo.BookCopies SET AcquisitionDate = @AcquisitionDate
                WHERE BatchId = @BatchId AND IsActive = 1", dto, tx);
            tx.Commit();
            return true;
        }
        catch { tx.Rollback(); throw; }
    }

    public async Task<IList<AcquisitionBatchDto>> GetByBatchIdAsync(int batchId)
    {
        using var c = _dbHelper.GetConnection();
        const string sql = @"
            SELECT ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                   bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes,
                   COUNT(CASE WHEN cp.IsActive = 1 THEN 1 END) AS ActiveCopyCount
            FROM dbo.AcquisitionBatchItems bi
            JOIN dbo.AcquisitionBatches ab ON ab.BatchId = bi.BatchId
            LEFT JOIN dbo.BookCopies cp ON cp.BatchItemId = bi.BatchItemId
            WHERE ab.BatchId = @batchId
            GROUP BY ab.BatchId, bi.BatchItemId, bi.BookId, ab.BatchCode, ab.AcquisitionDate,
                     bi.UnitPrice, bi.Quantity, ab.SupplierName, ab.Notes
            ORDER BY bi.BatchItemId";
        return (await c.QueryAsync<AcquisitionBatchDto>(sql, new { batchId })).ToList();
    }
}
