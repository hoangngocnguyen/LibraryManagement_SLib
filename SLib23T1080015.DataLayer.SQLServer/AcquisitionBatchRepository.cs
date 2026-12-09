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
            var totalCopies = rows.Sum(x => (long)x.Copies.Count);
            if (totalCopies > 0 && nextBarcode + totalCopies - 1 > 999999)
                throw new InvalidOperationException("Đã hết dải mã vạch trong năm hiện tại.");

            var batchId = await c.ExecuteScalarAsync<int>(@"
                INSERT dbo.AcquisitionBatches(BatchCode, AcquisitionDate, SupplierName, Notes, EmployeeId)
                VALUES(@BatchCode, @AcquisitionDate, @SupplierName, @Notes, @EmployeeId);
                SELECT CAST(SCOPE_IDENTITY() AS int);", batch, tx);

            var ids = new List<int>();
            foreach (var (item, copies) in rows)
            {
                item.BatchId = batchId;
                var itemId = await c.ExecuteScalarAsync<int>(@"
                    INSERT dbo.AcquisitionBatchItems(BatchId, BookId, UnitPrice, Quantity)
                    VALUES(@BatchId, @BookId, @UnitPrice, @Quantity);
                    SELECT CAST(SCOPE_IDENTITY() AS int);", item, tx);
                if (copies.Count == 0) continue;
                var template = copies[0];
                var insertedIds = await c.QueryAsync<int>(@"
                    ;WITH Numbers AS
                    (
                        SELECT TOP (@Quantity)
                               CONVERT(int, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1) AS OffsetValue
                        FROM sys.all_objects AS a
                        CROSS JOIN sys.all_objects AS b
                    )
                    INSERT dbo.BookCopies
                        (BookId, Barcode, BatchId, BatchItemId, LocationId, AcquisitionDate, AcquisitionPrice,
                         CopyCondition, CopyStatus, Notes, IsActive)
                    OUTPUT INSERTED.BookCopyId
                    SELECT @BookId,
                           CONCAT(@BarcodeYear, RIGHT('000000' + CONVERT(varchar(20), @BarcodeStart + OffsetValue), 6)),
                           @BatchId, @BatchItemId, @LocationId, @AcquisitionDate, @AcquisitionPrice,
                           @CopyCondition, @CopyStatus, @Notes, 1
                    FROM Numbers;",
                    new
                    {
                        Quantity = copies.Count,
                        BookId = template.BookId,
                        BarcodeYear = barcodeYear,
                        BarcodeStart = nextBarcode,
                        BatchId = batchId,
                        BatchItemId = itemId,
                        template.LocationId,
                        AcquisitionDate = batch.AcquisitionDate,
                        AcquisitionPrice = item.UnitPrice,
                        template.CopyCondition,
                        template.CopyStatus,
                        template.Notes
                    }, tx);
                ids.AddRange(insertedIds);
                nextBarcode += copies.Count;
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

    public async Task<(IList<AcquisitionListDto> Items, int TotalCount)> SearchAsync(AcquisitionSearchFilter filter)
    {
        var keyword = string.IsNullOrWhiteSpace(filter.SearchKeyword) ? null : filter.SearchKeyword.Trim();
        var page = Math.Max(1, filter.PageIndex);
        var size = Math.Clamp(filter.PageSize, 1, 100);

        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (keyword is not null)
        {
            conditions.Add(@"(ab.BatchCode LIKE @Like
                OR ab.SupplierName LIKE @Like
                OR ab.Notes LIKE @Like
                OR LTRIM(RTRIM(CONCAT(e.LastName, N' ', e.FirstName))) LIKE @Like)");
            parameters.Add("Like", $"%{keyword}%");
        }

        if (filter.FromDate.HasValue)
        {
            conditions.Add("ab.AcquisitionDate >= @FromDate");
            parameters.Add("FromDate", filter.FromDate.Value.Date);
        }

        if (filter.ToDate.HasValue)
        {
            conditions.Add("ab.AcquisitionDate <= @ToDate");
            parameters.Add("ToDate", filter.ToDate.Value.Date);
        }

        if (filter.EmployeeId.HasValue && filter.EmployeeId.Value > 0)
        {
            conditions.Add("ab.EmployeeId = @EmployeeId");
            parameters.Add("EmployeeId", filter.EmployeeId.Value);
        }

        var where = conditions.Count > 0
            ? " WHERE " + string.Join(" AND ", conditions)
            : string.Empty;

        var orderBy = (filter.SortBy ?? "newest").Trim().ToLowerInvariant() switch
        {
            "oldest" => "AcquisitionDate ASC, BatchId ASC",
            "amount_desc" => "TotalAmount DESC, AcquisitionDate DESC, BatchId DESC",
            "amount_asc" => "TotalAmount ASC, AcquisitionDate DESC, BatchId DESC",
            "copies_desc" => "TotalCopies DESC, AcquisitionDate DESC, BatchId DESC",
            "code_asc" => "BatchCode ASC",
            "code_desc" => "BatchCode DESC",
            _ => "AcquisitionDate DESC, BatchId DESC"
        };

        parameters.Add("Offset", (page - 1) * size);
        parameters.Add("Size", size);

        using var c = _dbHelper.GetConnection();

        var total = await c.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*)
            FROM dbo.AcquisitionBatches ab
            LEFT JOIN dbo.Employees e ON e.EmployeeId = ab.EmployeeId" + where,
            parameters);

        var listSql = $@"
            ;WITH BatchSummary AS (
                SELECT
                    ab.BatchId,
                    ab.BatchCode,
                    ab.AcquisitionDate,
                    ab.SupplierName,
                    ab.Notes,
                    ab.EmployeeId,
                    NULLIF(LTRIM(RTRIM(CONCAT(e.LastName, N' ', e.FirstName))), N'') AS CreatedByName,
                    ab.CreatedAt,
                    COUNT(DISTINCT bi.BookId) AS BookTitleCount,
                    COALESCE(SUM(bi.Quantity), 0) AS TotalCopies,
                    COALESCE(SUM(CAST(bi.Quantity AS DECIMAL(18,2)) * COALESCE(bi.UnitPrice, 0)), 0) AS TotalAmount
                FROM dbo.AcquisitionBatches ab
                LEFT JOIN dbo.Employees e ON e.EmployeeId = ab.EmployeeId
                LEFT JOIN dbo.AcquisitionBatchItems bi ON bi.BatchId = ab.BatchId
                {where}
                GROUP BY ab.BatchId, ab.BatchCode, ab.AcquisitionDate, ab.SupplierName, ab.Notes,
                         ab.EmployeeId, e.LastName, e.FirstName, ab.CreatedAt
            )
            SELECT BatchId, BatchCode, AcquisitionDate, SupplierName, Notes, EmployeeId,
                   CreatedByName, CreatedAt, BookTitleCount, TotalCopies, TotalAmount
            FROM BatchSummary
            ORDER BY {orderBy}
            OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY;";

        var items = (await c.QueryAsync<AcquisitionListDto>(listSql, parameters)).ToList();
        return (items, total);
    }

    public async Task<AcquisitionDetailDto?> GetDetailByIdAsync(int batchId)
    {
        using var c = _dbHelper.GetConnection();

        const string headerSql = @"
            SELECT ab.BatchId, ab.BatchCode, ab.AcquisitionDate, ab.SupplierName, ab.Notes,
                   ab.EmployeeId,
                   NULLIF(LTRIM(RTRIM(CONCAT(e.LastName, N' ', e.FirstName))), N'') AS CreatedByName,
                   ab.CreatedAt
            FROM dbo.AcquisitionBatches ab
            LEFT JOIN dbo.Employees e ON e.EmployeeId = ab.EmployeeId
            WHERE ab.BatchId = @batchId";

        var detail = await c.QueryFirstOrDefaultAsync<AcquisitionDetailDto>(headerSql, new { batchId });
        if (detail is null)
            return null;

        const string itemsSql = @"
            SELECT bi.BatchItemId, bi.BookId, b.Title AS BookTitle, b.ISBN, b.CoverImagePath,
                   bi.Quantity, bi.UnitPrice
            FROM dbo.AcquisitionBatchItems bi
            JOIN dbo.Books b ON b.BookId = bi.BookId
            WHERE bi.BatchId = @batchId
            ORDER BY bi.BatchItemId";

        var items = (await c.QueryAsync<AcquisitionDetailItemDto>(itemsSql, new { batchId })).ToList();

        const string copiesSql = @"
            SELECT cp.BookCopyId,
                   COALESCE(cp.BatchItemId, 0) AS BatchItemId,
                   cp.BookId,
                   cp.Barcode,
                   loc.LocationName,
                   cp.CopyCondition,
                   cp.CopyStatus,
                   cp.IsActive
            FROM dbo.BookCopies cp
            LEFT JOIN dbo.Locations loc ON loc.LocationId = cp.LocationId
            WHERE cp.BatchId = @batchId
            ORDER BY cp.Barcode ASC, cp.BookCopyId ASC";

        var copies = (await c.QueryAsync<AcquisitionCopyCodeDto>(copiesSql, new { batchId })).ToList();

        var copiesByItem = copies
            .Where(x => x.BatchItemId > 0)
            .GroupBy(x => x.BatchItemId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var legacyCopiesByBook = copies
            .Where(x => x.BatchItemId == 0)
            .GroupBy(x => x.BookId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var item in items)
        {
            if (copiesByItem.TryGetValue(item.BatchItemId, out var linked))
                item.Copies.AddRange(linked);
            if (legacyCopiesByBook.TryGetValue(item.BookId, out var legacy))
                item.Copies.AddRange(legacy);
        }

        detail.Items = items;
        return detail;
    }
}
