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
        using var connection = _dbHelper.GetConnection();
        const string sql = @"
            SELECT ab.BatchId, ab.BookId, ab.BatchCode, ab.AcquisitionDate,
                   ab.UnitPrice, ab.Quantity, ab.SupplierName, ab.Notes,
                   COUNT(CASE WHEN cp.IsActive = 1 THEN 1 END) AS ActiveCopyCount
            FROM dbo.AcquisitionBatches ab
            LEFT JOIN dbo.BookCopies cp ON cp.BatchId = ab.BatchId
            WHERE ab.BookId = @bookId
            GROUP BY ab.BatchId, ab.BookId, ab.BatchCode, ab.AcquisitionDate,
                     ab.UnitPrice, ab.Quantity, ab.SupplierName, ab.Notes
            ORDER BY ab.AcquisitionDate DESC, ab.BatchId DESC";

        return (await connection.QueryAsync<AcquisitionBatchDto>(sql, new { bookId })).ToList();
    }

    public async Task<AcquisitionBatchDto?> GetByIdAsync(int batchId, int bookId)
    {
        using var connection = _dbHelper.GetConnection();
        const string sql = @"
            SELECT ab.BatchId, ab.BookId, ab.BatchCode, ab.AcquisitionDate,
                   ab.UnitPrice, ab.Quantity, ab.SupplierName, ab.Notes,
                   COUNT(CASE WHEN cp.IsActive = 1 THEN 1 END) AS ActiveCopyCount
            FROM dbo.AcquisitionBatches ab
            LEFT JOIN dbo.BookCopies cp ON cp.BatchId = ab.BatchId
            WHERE ab.BatchId = @batchId AND ab.BookId = @bookId
            GROUP BY ab.BatchId, ab.BookId, ab.BatchCode, ab.AcquisitionDate,
                     ab.UnitPrice, ab.Quantity, ab.SupplierName, ab.Notes";

        return await connection.QueryFirstOrDefaultAsync<AcquisitionBatchDto>(sql, new { batchId, bookId });
    }

    public async Task<IList<int>> CreateWithCopiesAsync(AcquisitionBatch batch, IEnumerable<BookCopy> copies)
    {
        var copyRows = copies.ToList();
        if (copyRows.Count == 0) return new List<int>();

        using var connection = _dbHelper.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            var dateCode = batch.AcquisitionDate.ToString("yyyyMMdd");
            var prefix = $"PN-{dateCode}-";
            var nextSequence = await connection.ExecuteScalarAsync<int>(@"
                SELECT COALESCE(MAX(TRY_CONVERT(INT, RIGHT(BatchCode, 3))), 0) + 1
                FROM dbo.AcquisitionBatches
                WHERE BookId = @BookId AND BatchCode LIKE @Prefix", 
                new { batch.BookId, Prefix = prefix + "%" }, transaction);

            batch.BatchCode = $"{prefix}{nextSequence:D3}";

            var batchId = await connection.ExecuteScalarAsync<int>(@"
                INSERT INTO dbo.AcquisitionBatches
                    (BookId, BatchCode, AcquisitionDate, UnitPrice, Quantity, SupplierName, Notes)
                VALUES
                    (@BookId, @BatchCode, @AcquisitionDate, @UnitPrice, @Quantity, @SupplierName, @Notes);
                SELECT CAST(SCOPE_IDENTITY() AS int);",
                batch, transaction);

            var ids = new List<int>(copyRows.Count);
            foreach (var copy in copyRows)
            {
                copy.BatchId = batchId;
                copy.AcquisitionDate = batch.AcquisitionDate;
                copy.AcquisitionPrice = batch.UnitPrice;

                var copyId = await connection.ExecuteScalarAsync<int>(@"
                    INSERT INTO dbo.BookCopies
                        (BookId, Barcode, BatchId, LocationId, AcquisitionDate, AcquisitionPrice,
                         CopyCondition, CopyStatus, Notes, IsActive)
                    VALUES
                        (@BookId, @Barcode, @BatchId, @LocationId, @AcquisitionDate, @AcquisitionPrice,
                         @CopyCondition, @CopyStatus, @Notes, 1);
                    SELECT CAST(SCOPE_IDENTITY() AS int);",
                    copy, transaction);
                ids.Add(copyId);
            }

            transaction.Commit();
            return ids;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAndSyncCopiesAsync(UpdateAcquisitionBatchDto dto)
    {
        using var connection = _dbHelper.GetConnection();
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();

        try
        {
            var batchUpdated = await connection.ExecuteAsync(@"
                UPDATE dbo.AcquisitionBatches
                SET AcquisitionDate = @AcquisitionDate,
                    UnitPrice = @UnitPrice,
                    SupplierName = @SupplierName,
                    Notes = @Notes
                WHERE BatchId = @BatchId AND BookId = @BookId",
                dto, transaction);

            if (batchUpdated == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(@"
                UPDATE dbo.BookCopies
                SET AcquisitionDate = @AcquisitionDate,
                    AcquisitionPrice = @UnitPrice
                WHERE BatchId = @BatchId AND BookId = @BookId AND IsActive = 1",
                dto, transaction);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}
