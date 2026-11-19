using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer;

public class BookCopyRepository(DbHelper dbHelper) : IBookCopyRepository
{
    private readonly DbHelper _dbHelper = dbHelper;
    private const string Select = @"SELECT cp.BookCopyId,cp.BookId,cp.Barcode,cp.LocationId,loc.LocationName,cp.AcquisitionDate,cp.AcquisitionPrice,cp.CopyCondition,cp.CopyStatus,cp.Notes FROM dbo.BookCopies cp LEFT JOIN dbo.Locations loc ON loc.LocationId=cp.LocationId";
    public async Task<IList<BookCopyItemDto>> GetByBookIdAsync(int bookId) { using var c=_dbHelper.GetConnection(); return (await c.QueryAsync<BookCopyItemDto>(Select+" WHERE cp.BookId=@bookId ORDER BY cp.BookCopyId DESC",new{bookId})).ToList(); }
    public async Task<BookCopy?> GetByIdAsync(int bookCopyId) { using var c=_dbHelper.GetConnection(); return await c.QueryFirstOrDefaultAsync<BookCopy>("SELECT * FROM dbo.BookCopies WHERE BookCopyId=@bookCopyId",new{bookCopyId}); }
    public async Task<BookCopyItemDto?> GetByBarcodeAsync(string barcode) { using var c=_dbHelper.GetConnection(); return await c.QueryFirstOrDefaultAsync<BookCopyItemDto>(Select+" WHERE cp.Barcode=@barcode",new{barcode}); }
    public async Task<int> AddAsync(BookCopy copy) { using var c=_dbHelper.GetConnection(); return await c.ExecuteScalarAsync<int>(@"INSERT dbo.BookCopies(BookId,Barcode,LocationId,AcquisitionDate,AcquisitionPrice,CopyCondition,CopyStatus) VALUES(@BookId,@Barcode,@LocationId,@AcquisitionDate,@AcquisitionPrice,@CopyCondition,@CopyStatus); SELECT CAST(SCOPE_IDENTITY() AS int);",copy); }
    public async Task<int> AddBatchAsync(IEnumerable<BookCopy> copies)
    {
        var rows=copies.ToList(); if(rows.Count==0)return 0;
        using var c=_dbHelper.GetConnection(); await c.OpenAsync(); using var tx=c.BeginTransaction();
        try { foreach(var row in rows) await c.ExecuteAsync("INSERT dbo.BookCopies(BookId,Barcode,LocationId,AcquisitionDate,AcquisitionPrice,CopyCondition,CopyStatus) VALUES(@BookId,@Barcode,@LocationId,@AcquisitionDate,@AcquisitionPrice,@CopyCondition,@CopyStatus)",row,tx); tx.Commit(); return rows.Count; }
        catch { tx.Rollback(); throw; }
    }
    public async Task<bool> UpdateAsync(BookCopy copy) { using var c=_dbHelper.GetConnection(); return await c.ExecuteAsync("UPDATE dbo.BookCopies SET LocationId=@LocationId,AcquisitionDate=@AcquisitionDate,AcquisitionPrice=@AcquisitionPrice,CopyCondition=@CopyCondition,CopyStatus=@CopyStatus,Notes=@Notes WHERE BookCopyId=@BookCopyId",copy)>0; }
    public async Task<bool> UpdateStatusAsync(int bookCopyId,string status,string? condition=null) { using var c=_dbHelper.GetConnection(); return await c.ExecuteAsync("UPDATE dbo.BookCopies SET CopyStatus=@status,CopyCondition=COALESCE(@condition,CopyCondition) WHERE BookCopyId=@bookCopyId",new{bookCopyId,status,condition})>0; }
    public async Task<bool> DeleteAsync(int bookCopyId) { using var c=_dbHelper.GetConnection(); return await c.ExecuteAsync("DELETE dbo.BookCopies WHERE BookCopyId=@bookCopyId",new{bookCopyId})>0; }
    public async Task<bool> IsInUseAsync(int bookCopyId) { using var c=_dbHelper.GetConnection(); return await c.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.LoanItems WHERE BookCopyId=@bookCopyId) THEN 1 ELSE 0 END",new{bookCopyId}); }
    public async Task<bool> IsBarcodeDuplicatedAsync(string barcode,int excludeId) { using var c=_dbHelper.GetConnection(); return await c.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE Barcode=@barcode AND BookCopyId<>@excludeId) THEN 1 ELSE 0 END",new{barcode,excludeId}); }
    public async Task<bool> IsOnLoanAsync(int bookCopyId) { using var c=_dbHelper.GetConnection(); return await c.ExecuteScalarAsync<bool>("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE BookCopyId=@bookCopyId AND CopyStatus='OnLoan') THEN 1 ELSE 0 END",new{bookCopyId}); }
}
