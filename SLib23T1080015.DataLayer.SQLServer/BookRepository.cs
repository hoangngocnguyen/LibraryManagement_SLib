using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class BookRepository(DbHelper dbHelper) : IBookRepository
{
    private readonly DbHelper _dbHelper = dbHelper;

    private const string ListSelect = @"
SELECT b.BookId, b.Title, b.ISBN, p.PublisherName, l.LanguageName, b.PublicationYear,
 b.CoverImagePath, b.IsActive,
 COALESCE((SELECT STRING_AGG(a.AuthorName, N', ') FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId), N'') AuthorsSummary,
 COALESCE((SELECT STRING_AGG(c.CategoryName, N', ') FROM dbo.BookCategories bc JOIN dbo.Categories c ON c.CategoryId=bc.CategoryId WHERE bc.BookId=b.BookId), N'') CategoriesSummary,
 (SELECT COUNT(*) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId) TotalCopies,
 (SELECT COUNT(*) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId AND cp.CopyStatus='Available') AvailableCopies
FROM dbo.Books b LEFT JOIN dbo.Publishers p ON p.PublisherId=b.PublisherId LEFT JOIN dbo.Languages l ON l.LanguageId=b.LanguageId";

    public async Task<(IList<BookListDto> Items, int TotalCount)> SearchAsync(BookSearchFilter filter)
    {
        const string where = @" WHERE (@Keyword IS NULL OR b.Title LIKE @Like OR b.ISBN LIKE @Like OR EXISTS
 (SELECT 1 FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId AND a.AuthorName LIKE @Like))
 AND (@CategoryId IS NULL OR EXISTS(SELECT 1 FROM dbo.BookCategories bc WHERE bc.BookId=b.BookId AND bc.CategoryId=@CategoryId))
 AND (@AuthorId IS NULL OR EXISTS(SELECT 1 FROM dbo.BookAuthors ba WHERE ba.BookId=b.BookId AND ba.AuthorId=@AuthorId))
 AND (@PublisherId IS NULL OR b.PublisherId=@PublisherId) AND (@LanguageId IS NULL OR b.LanguageId=@LanguageId)
 AND (@OnlyAvailable IS NULL OR @OnlyAvailable=0 OR EXISTS(SELECT 1 FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId AND cp.CopyStatus='Available'))";
        var args = new { Keyword = string.IsNullOrWhiteSpace(filter.SearchKeyword) ? null : filter.SearchKeyword.Trim(), Like = $"%{filter.SearchKeyword?.Trim()}%", filter.CategoryId, filter.AuthorId, filter.PublisherId, filter.LanguageId, filter.OnlyAvailable };
        using var connection = _dbHelper.GetConnection();
        var total = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Books b" + where, args);
        var page = Math.Max(1, filter.PageIndex); var size = Math.Clamp(filter.PageSize, 1, 100);
        var items = await connection.QueryAsync<BookListDto>(ListSelect + where + " ORDER BY b.Title OFFSET @Offset ROWS FETCH NEXT @Size ROWS ONLY", new { args.Keyword, args.Like, args.CategoryId, args.AuthorId, args.PublisherId, args.LanguageId, args.OnlyAvailable, Offset = (page - 1) * size, Size = size });
        return (items.ToList(), total);
    }

    public async Task<BookDetailDto?> GetDetailAsync(int bookId)
    {
        using var connection = _dbHelper.GetConnection();
        var detail = await connection.QueryFirstOrDefaultAsync<BookDetailDto>(@"SELECT b.BookId,b.Title,b.ISBN,p.PublisherName,l.LanguageName,b.PublicationYear,b.CoverImagePath,b.IsActive,b.Subtitle,b.Edition,b.Description,b.PageCount,b.PublisherId,b.LanguageId,
 COALESCE((SELECT STRING_AGG(a.AuthorName,N', ') FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId),N'') AuthorsSummary,
 COALESCE((SELECT STRING_AGG(c.CategoryName,N', ') FROM dbo.BookCategories bc JOIN dbo.Categories c ON c.CategoryId=bc.CategoryId WHERE bc.BookId=b.BookId),N'') CategoriesSummary,
 (SELECT COUNT(*) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId) TotalCopies,
 (SELECT COUNT(*) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId AND cp.CopyStatus='Available') AvailableCopies
 FROM dbo.Books b LEFT JOIN dbo.Publishers p ON p.PublisherId=b.PublisherId LEFT JOIN dbo.Languages l ON l.LanguageId=b.LanguageId WHERE b.BookId=@bookId", new { bookId });
        if (detail == null) return null;
        detail.AuthorIds = (await connection.QueryAsync<int>("SELECT AuthorId FROM dbo.BookAuthors WHERE BookId=@bookId ORDER BY AuthorOrder", new { bookId })).ToList();
        detail.CategoryIds = (await connection.QueryAsync<int>("SELECT CategoryId FROM dbo.BookCategories WHERE BookId=@bookId", new { bookId })).ToList();
        detail.Copies = (await connection.QueryAsync<BookCopyItemDto>(@"SELECT cp.BookCopyId,cp.BookId,cp.Barcode,cp.LocationId,loc.LocationName,cp.AcquisitionDate,cp.AcquisitionPrice,cp.CopyCondition,cp.CopyStatus,cp.Notes FROM dbo.BookCopies cp LEFT JOIN dbo.Locations loc ON loc.LocationId=cp.LocationId WHERE cp.BookId=@bookId ORDER BY cp.BookCopyId DESC", new { bookId })).ToList();
        return detail;
    }

    public async Task<Book?> GetByIdAsync(int bookId)
    {
        using var c = _dbHelper.GetConnection(); return await c.QueryFirstOrDefaultAsync<Book>("SELECT * FROM dbo.Books WHERE BookId=@bookId", new { bookId });
    }

    public async Task<int> AddAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds)
    {
        using var c = _dbHelper.GetConnection(); await c.OpenAsync(); using var tx = c.BeginTransaction();
        try
        {
            var id = await c.ExecuteScalarAsync<int>(@"INSERT dbo.Books(ISBN,Title,Subtitle,PublisherId,LanguageId,PublicationYear,Edition,Description,PageCount,CoverImagePath,IsActive) VALUES(@ISBN,@Title,@Subtitle,@PublisherId,@LanguageId,@PublicationYear,@Edition,@Description,@PageCount,@CoverImagePath,1); SELECT CAST(SCOPE_IDENTITY() AS int);", book, tx);
            await InsertLinks(c, tx, id, authorIds, categoryIds); tx.Commit(); return id;
        }
        catch { tx.Rollback(); throw; }
    }

    public async Task<bool> UpdateAsync(Book book, IEnumerable<int> authorIds, IEnumerable<int> categoryIds)
    {
        using var c = _dbHelper.GetConnection(); await c.OpenAsync(); using var tx = c.BeginTransaction();
        try
        {
            var count = await c.ExecuteAsync(@"UPDATE dbo.Books SET ISBN=@ISBN,Title=@Title,Subtitle=@Subtitle,PublisherId=@PublisherId,LanguageId=@LanguageId,PublicationYear=@PublicationYear,Edition=@Edition,Description=@Description,PageCount=@PageCount,CoverImagePath=@CoverImagePath,UpdatedAt=SYSDATETIME() WHERE BookId=@BookId", book, tx);
            if (count == 0) { tx.Rollback(); return false; }
            await c.ExecuteAsync("DELETE dbo.BookAuthors WHERE BookId=@BookId; DELETE dbo.BookCategories WHERE BookId=@BookId", new { book.BookId }, tx);
            await InsertLinks(c, tx, book.BookId, authorIds, categoryIds); tx.Commit(); return true;
        }
        catch { tx.Rollback(); throw; }
    }

    private static async Task InsertLinks(System.Data.IDbConnection c, System.Data.IDbTransaction tx, int id, IEnumerable<int> authors, IEnumerable<int> categories)
    {
        var ordered = authors.Distinct().ToList();
        for (var i = 0; i < ordered.Count; i++) await c.ExecuteAsync("INSERT dbo.BookAuthors(BookId,AuthorId,AuthorOrder) VALUES(@id,@author,@order)", new { id, author = ordered[i], order = i + 1 }, tx);
        foreach (var category in categories.Distinct()) await c.ExecuteAsync("INSERT dbo.BookCategories(BookId,CategoryId) VALUES(@id,@category)", new { id, category }, tx);
    }

    public async Task<bool> SoftDeleteAsync(int bookId) { using var c = _dbHelper.GetConnection(); return await c.ExecuteAsync("UPDATE dbo.Books SET IsActive=0,UpdatedAt=SYSDATETIME() WHERE BookId=@bookId", new { bookId }) > 0; }
    public async Task<bool> RestoreAsync(int bookId) { using var c = _dbHelper.GetConnection(); return await c.ExecuteAsync("UPDATE dbo.Books SET IsActive=1,UpdatedAt=SYSDATETIME() WHERE BookId=@bookId", new { bookId }) > 0; }
    public async Task<bool> HasOnLoanCopiesAsync(int bookId) { using var c = _dbHelper.GetConnection(); return await c.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE BookId=@bookId AND CopyStatus='OnLoan') THEN 1 ELSE 0 END", new { bookId }); }
    public async Task<bool> IsIsbnDuplicatedAsync(string isbn, int excludeBookId) { using var c = _dbHelper.GetConnection(); return await c.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Books WHERE ISBN=@isbn AND BookId<>@excludeBookId) THEN 1 ELSE 0 END", new { isbn, excludeBookId }); }
}
