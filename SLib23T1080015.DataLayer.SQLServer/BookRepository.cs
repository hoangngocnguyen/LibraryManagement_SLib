using System.Data;
using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class BookRepository(DbHelper dbHelper) : IBookRepository
{
    private readonly DbHelper _dbHelper = dbHelper;

    private const string ListSelect = @"
        SELECT 
            b.BookId, 
            b.Title, 
            b.ISBN, 
            p.PublisherName, 
            l.LanguageName, 
            b.PublicationYear,
            b.CoverImagePath, 
            b.IsActive,
            COALESCE((
                SELECT STRING_AGG(a.AuthorName, N', ') 
                FROM dbo.BookAuthors ba 
                JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId 
                WHERE ba.BookId = b.BookId
            ), N'') AS AuthorsSummary,
            COALESCE((
                SELECT STRING_AGG(c.CategoryName, N', ') 
                FROM dbo.BookCategories bc 
                JOIN dbo.Categories c ON c.CategoryId = bc.CategoryId 
                WHERE bc.BookId = b.BookId
            ), N'') AS CategoriesSummary,
            (
                SELECT COUNT(*) 
                FROM dbo.BookCopies cp 
                WHERE cp.BookId = b.BookId AND cp.IsActive = 1
            ) AS TotalCopies,
            (
                SELECT COUNT(*) 
                FROM dbo.BookCopies cp 
                WHERE cp.BookId = b.BookId AND cp.IsActive = 1 AND cp.CopyStatus = 'Available'
            ) AS AvailableCopies,
            CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.BookCopies cp
                LEFT JOIN dbo.LoanItems li ON li.BookCopyId = cp.BookCopyId
                WHERE cp.BookId = b.BookId
                  AND (li.BookCopyId IS NOT NULL OR cp.CopyStatus IN ('OnLoan', 'Reserved'))
            ) THEN 0 ELSE 1 END AS CanDeletePermanently
        FROM dbo.Books b 
        LEFT JOIN dbo.Publishers p ON p.PublisherId = b.PublisherId 
        LEFT JOIN dbo.Languages l ON l.LanguageId = b.LanguageId";

    public async Task<(IList<BookListDto> Items, int TotalCount)> SearchAsync(BookSearchFilter filter)
    {
        var categoryIds = (filter.CategoryIds ?? []).Where(id => id > 0).Distinct().ToList();
        var authorIds = (filter.AuthorIds ?? []).Where(id => id > 0).Distinct().ToList();
        var publisherIds = (filter.PublisherIds ?? []).Where(id => id > 0).Distinct().ToList();
        var languageIds = (filter.LanguageIds ?? []).Where(id => id > 0).Distinct().ToList();

        var keyword = string.IsNullOrWhiteSpace(filter.SearchKeyword) ? null : filter.SearchKeyword.Trim();
        var page = Math.Max(1, filter.PageIndex);
        var size = Math.Clamp(filter.PageSize, 1, 100);

        var conditions = new List<string>();
        var parameters = new DynamicParameters();

        if (!filter.IncludeInactive)
        {
            conditions.Add("b.IsActive = 1");
        }

        if (keyword is not null)
        {
            conditions.Add(@"(b.Title LIKE @Like OR b.ISBN LIKE @Like OR EXISTS (
                SELECT 1
                FROM dbo.BookAuthors ba
                JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId
                WHERE ba.BookId = b.BookId AND a.AuthorName LIKE @Like
            ))");
            parameters.Add("Like", $"%{keyword}%");
        }

        if (categoryIds.Count > 0)
        {
            conditions.Add(@"EXISTS (
                SELECT 1
                FROM dbo.BookCategories bc
                WHERE bc.BookId = b.BookId AND bc.CategoryId IN @CategoryIds
            )");
            parameters.Add("CategoryIds", categoryIds);
        }

        if (authorIds.Count > 0)
        {
            conditions.Add(@"EXISTS (
                SELECT 1
                FROM dbo.BookAuthors ba
                WHERE ba.BookId = b.BookId AND ba.AuthorId IN @AuthorIds
            )");
            parameters.Add("AuthorIds", authorIds);
        }

        if (publisherIds.Count > 0)
        {
            conditions.Add("b.PublisherId IN @PublisherIds");
            parameters.Add("PublisherIds", publisherIds);
        }

        if (languageIds.Count > 0)
        {
            conditions.Add("b.LanguageId IN @LanguageIds");
            parameters.Add("LanguageIds", languageIds);
        }

        var stockStatus = !string.IsNullOrWhiteSpace(filter.StockStatus)
            ? filter.StockStatus.Trim().ToLowerInvariant()
            : (filter.OnlyAvailable == true ? "available" : null);

        if (stockStatus == "available")
        {
            conditions.Add(@"EXISTS (
                SELECT 1
                FROM dbo.BookCopies cp
                WHERE cp.BookId = b.BookId AND cp.IsActive = 1 AND cp.CopyStatus = 'Available'
            )");
        }
        else if (stockStatus == "out_of_stock")
        {
            conditions.Add(@"NOT EXISTS (
                SELECT 1
                FROM dbo.BookCopies cp
                WHERE cp.BookId = b.BookId AND cp.IsActive = 1 AND cp.CopyStatus = 'Available'
            )");
        }

        var where = conditions.Count > 0
            ? " WHERE " + string.Join(" AND ", conditions)
            : string.Empty;

        parameters.Add("Offset", (page - 1) * size);
        parameters.Add("Size", size);

        var orderBy = (filter.SortBy ?? "newest").Trim().ToLowerInvariant() switch
        {
            "title_asc"      => "b.Title ASC, b.BookId DESC",
            "title_desc"     => "b.Title DESC, b.BookId DESC",
            "available_desc" => "AvailableCopies DESC, b.Title ASC",
            "available_asc"  => "AvailableCopies ASC, b.Title ASC",
            "year_desc"      => "COALESCE(b.PublicationYear, 0) DESC, b.BookId DESC",
            "year_asc"       => "CASE WHEN b.PublicationYear IS NULL THEN 1 ELSE 0 END ASC, b.PublicationYear ASC, b.BookId DESC",
            _                => "COALESCE(b.UpdatedAt, b.CreatedAt) DESC, b.BookId DESC"
        };

        using var connection = _dbHelper.GetConnection();

        var total = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Books b" + where,
            parameters
        );

        var items = await connection.QueryAsync<BookListDto>(
            ListSelect + where + $" ORDER BY {orderBy} OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY",
            parameters
        );

        return (items.ToList(), total);
    }

    public async Task<BookDetailDto?> GetDetailAsync(int bookId)
    {
        using var connection = _dbHelper.GetConnection();

        const string detailSql = @"
            SELECT 
                b.BookId, 
                b.Title, 
                b.ISBN, 
                p.PublisherName, 
                l.LanguageName, 
                b.PublicationYear, 
                b.CoverImagePath, 
                b.IsActive, 
                b.Subtitle, 
                b.Edition, 
                b.Description, 
                b.PageCount, 
                b.PublisherId, 
                b.LanguageId,
                COALESCE((
                    SELECT STRING_AGG(a.AuthorName, N', ') 
                    FROM dbo.BookAuthors ba 
                    JOIN dbo.Authors a ON a.AuthorId = ba.AuthorId 
                    WHERE ba.BookId = b.BookId
                ), N'') AS AuthorsSummary,
                COALESCE((
                    SELECT STRING_AGG(c.CategoryName, N', ') 
                    FROM dbo.BookCategories bc 
                    JOIN dbo.Categories c ON c.CategoryId = bc.CategoryId 
                    WHERE bc.BookId = b.BookId
                ), N'') AS CategoriesSummary,
                (
                    SELECT COUNT(*) 
                    FROM dbo.BookCopies cp 
                    WHERE cp.BookId = b.BookId AND cp.IsActive = 1
                ) AS TotalCopies,
                (
                    SELECT COUNT(*) 
                    FROM dbo.BookCopies cp 
                    WHERE cp.BookId = b.BookId AND cp.IsActive = 1 AND cp.CopyStatus = 'Available'
                ) AS AvailableCopies,
                CASE WHEN EXISTS (
                    SELECT 1
                    FROM dbo.BookCopies cp
                    LEFT JOIN dbo.LoanItems li ON li.BookCopyId = cp.BookCopyId
                    WHERE cp.BookId = b.BookId
                      AND (li.BookCopyId IS NOT NULL OR cp.CopyStatus IN ('OnLoan', 'Reserved'))
                ) THEN 0 ELSE 1 END AS CanDeletePermanently
            FROM dbo.Books b 
            LEFT JOIN dbo.Publishers p ON p.PublisherId = b.PublisherId 
            LEFT JOIN dbo.Languages l ON l.LanguageId = b.LanguageId 
            WHERE b.BookId = @bookId";

        var detail = await connection.QueryFirstOrDefaultAsync<BookDetailDto>(detailSql, new { bookId });
        if (detail == null)
        {
            return null;
        }

        detail.AuthorIds = (await connection.QueryAsync<int>(
            "SELECT AuthorId FROM dbo.BookAuthors WHERE BookId = @bookId ORDER BY AuthorOrder",
            new { bookId }
        )).ToList();

        detail.CategoryIds = (await connection.QueryAsync<int>(
            "SELECT CategoryId FROM dbo.BookCategories WHERE BookId = @bookId",
            new { bookId }
        )).ToList();

        const string copiesSql = @"
            SELECT 
                cp.BookCopyId, 
                cp.BookId, 
                cp.BatchId,
                ab.BatchCode,
                cp.Barcode, 
                cp.LocationId, 
                loc.LocationName, 
                cp.AcquisitionDate, 
                cp.AcquisitionPrice, 
                cp.CopyCondition, 
                cp.CopyStatus, 
                cp.Notes 
            FROM dbo.BookCopies cp 
            LEFT JOIN dbo.Locations loc ON loc.LocationId = cp.LocationId
            LEFT JOIN dbo.AcquisitionBatches ab ON ab.BatchId = cp.BatchId 
            WHERE cp.BookId = @bookId AND cp.IsActive = 1
            ORDER BY cp.Barcode DESC, cp.BookCopyId DESC";

        detail.Copies = (await connection.QueryAsync<BookCopyItemDto>(copiesSql, new { bookId })).ToList();

        return detail;
    }

    public async Task<Book?> GetByIdAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.QueryFirstOrDefaultAsync<Book>(
            "SELECT * FROM dbo.Books WHERE BookId = @bookId",
            new { bookId }
        );
    }

    public async Task<int> AddAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds)
    {
        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();

        try
        {
            const string insertSql = @"
                INSERT dbo.Books (
                    ISBN, Title, Subtitle, PublisherId, LanguageId, 
                    PublicationYear, Edition, Description, PageCount, CoverImagePath, IsActive
                ) 
                VALUES (
                    @ISBN, @Title, @Subtitle, @PublisherId, @LanguageId, 
                    @PublicationYear, @Edition, @Description, @PageCount, @CoverImagePath, 1
                ); 
                SELECT CAST(SCOPE_IDENTITY() AS int);";

            var id = await c.ExecuteScalarAsync<int>(insertSql, book, tx);
            await InsertLinks(c, tx, id, authorIds, categoryIds);
            tx.Commit();

            return id;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds)
    {
        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();

        try
        {
            const string updateSql = @"
                UPDATE dbo.Books 
                SET ISBN = @ISBN,
                    Title = @Title,
                    Subtitle = @Subtitle,
                    PublisherId = @PublisherId,
                    LanguageId = @LanguageId,
                    PublicationYear = @PublicationYear,
                    Edition = @Edition,
                    Description = @Description,
                    PageCount = @PageCount,
                    CoverImagePath = @CoverImagePath,
                    UpdatedAt = SYSDATETIME() 
                WHERE BookId = @BookId";

            var count = await c.ExecuteAsync(updateSql, book, tx);
            if (count == 0)
            {
                tx.Rollback();
                return false;
            }

            await c.ExecuteAsync(
                "DELETE dbo.BookAuthors WHERE BookId = @BookId; DELETE dbo.BookCategories WHERE BookId = @BookId",
                new { book.BookId },
                tx
            );

            await InsertLinks(c, tx, book.BookId, authorIds, categoryIds);
            tx.Commit();

            return true;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static async Task InsertLinks(
        IDbConnection c,
        IDbTransaction tx,
        int id,
        IEnumerable<int> authors,
        IEnumerable<int> categories)
    {
        var ordered = authors.Distinct().ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            await c.ExecuteAsync(
                "INSERT dbo.BookAuthors (BookId, AuthorId, AuthorOrder) VALUES (@id, @author, @order)",
                new { id, author = ordered[i], order = i + 1 },
                tx
            );
        }

        foreach (var category in categories.Distinct())
        {
            await c.ExecuteAsync(
                "INSERT dbo.BookCategories (BookId, CategoryId) VALUES (@id, @category)",
                new { id, category },
                tx
            );
        }
    }

    public async Task<bool> SoftDeleteAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(
            "UPDATE dbo.Books SET IsActive = 0, UpdatedAt = SYSDATETIME() WHERE BookId = @bookId",
            new { bookId }
        ) > 0;
    }

    public async Task<bool> RestoreAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteAsync(
            "UPDATE dbo.Books SET IsActive = 1, UpdatedAt = SYSDATETIME() WHERE BookId = @bookId",
            new { bookId }
        ) > 0;
    }

    public async Task<bool> HasOnLoanCopiesAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.BookCopies WHERE BookId = @bookId AND IsActive = 1 AND CopyStatus = 'OnLoan') THEN 1 ELSE 0 END",
            new { bookId }
        );
    }

    public async Task<bool> IsIsbnDuplicatedAsync(string isbn, int excludeBookId)
    {
        using var c = _dbHelper.GetConnection();
        return await c.ExecuteScalarAsync<bool>(
            "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Books WHERE ISBN = @isbn AND BookId <> @excludeBookId) THEN 1 ELSE 0 END",
            new { isbn, excludeBookId }
        );
    }

    public async Task<(int DeletedCount, int BlockedCount, IList<string> CoverPaths)> DeletePermanentBatchAsync(IEnumerable<int> bookIds)
    {
        var ids = bookIds.Where(id => id > 0).Distinct().ToList();
        if (ids.Count == 0)
            return (0, 0, Array.Empty<string>());

        using var c = _dbHelper.GetConnection();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        try
        {
            const string checkSql = @"
                SELECT b.BookId,
                       b.CoverImagePath,
                       CASE WHEN EXISTS (
                           SELECT 1
                           FROM dbo.BookCopies cp
                           LEFT JOIN dbo.LoanItems li ON li.BookCopyId = cp.BookCopyId
                           WHERE cp.BookId = b.BookId
                             AND (li.BookCopyId IS NOT NULL OR cp.CopyStatus IN ('OnLoan', 'Reserved'))
                       ) THEN 0 ELSE 1 END AS CanDelete
                FROM dbo.Books b
                WHERE b.BookId IN @ids";

            var rows = (await c.QueryAsync<(int BookId, string? CoverImagePath, bool CanDelete)>(checkSql, new { ids }, tx)).ToList();
            var validIds = rows.Where(r => r.CanDelete).Select(r => r.BookId).ToList();
            var blockedCount = rows.Count(r => !r.CanDelete);
            var coverPaths = rows.Where(r => r.CanDelete && !string.IsNullOrWhiteSpace(r.CoverImagePath))
                                 .Select(r => r.CoverImagePath!)
                                 .ToList();

            if (validIds.Count == 0)
            {
                tx.Rollback();
                return (0, blockedCount, Array.Empty<string>());
            }

            // Lưu các BatchId bị ảnh hưởng để dọn phiếu nhập rỗng nếu không còn dòng nào
            var affectedBatchIds = (await c.QueryAsync<int>(
                "SELECT DISTINCT BatchId FROM dbo.AcquisitionBatchItems WHERE BookId IN @validIds",
                new { validIds }, tx)).ToList();

            // Xóa theo đúng thứ tự khóa ngoại
            await c.ExecuteAsync("DELETE dbo.BookCopies WHERE BookId IN @validIds", new { validIds }, tx);
            await c.ExecuteAsync("DELETE dbo.AcquisitionBatchItems WHERE BookId IN @validIds", new { validIds }, tx);

            if (affectedBatchIds.Count > 0)
            {
                await c.ExecuteAsync(@"
                    DELETE dbo.AcquisitionBatches
                    WHERE BatchId IN @affectedBatchIds
                      AND NOT EXISTS (SELECT 1 FROM dbo.AcquisitionBatchItems bi WHERE bi.BatchId = dbo.AcquisitionBatches.BatchId)",
                    new { affectedBatchIds }, tx);
            }

            await c.ExecuteAsync("DELETE dbo.BookAuthors WHERE BookId IN @validIds", new { validIds }, tx);
            await c.ExecuteAsync("DELETE dbo.BookCategories WHERE BookId IN @validIds", new { validIds }, tx);
            var deletedCount = await c.ExecuteAsync("DELETE dbo.Books WHERE BookId IN @validIds", new { validIds }, tx);

            tx.Commit();
            return (deletedCount, blockedCount, coverPaths);
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}