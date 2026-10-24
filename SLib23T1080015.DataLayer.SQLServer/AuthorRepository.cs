using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;
using System.Net;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Authors (tác giả) bằng Dapper.
    /// </summary>
    public class AuthorRepository : IAuthorRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public AuthorRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ tác giả, sắp xếp theo AuthorName.
        /// </summary>
        /// <returns>Danh sách tác giả; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<Author>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Authors ORDER BY AuthorName";
            var data = await connection.QueryAsync<Author>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một tác giả dựa vào mã.
        /// </summary>
        /// <param name="id">Mã tác giả (AuthorId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Author?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Authors WHERE AuthorId = @id";
            return await connection.QueryFirstOrDefaultAsync<Author>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một tác giả mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (AuthorId do CSDL tự sinh).</param>
        /// <returns>Mã (AuthorId) vừa được sinh.</returns>
        public async Task<int> AddAsync(Author data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Authors(AuthorName, Biography, BirthDate, DeathDate, IsActive)
                           VALUES (@AuthorName, @Biography, @BirthDate, @DeathDate, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một tác giả, xác định bởi AuthorId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(Author data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Authors
                           SET AuthorName = @AuthorName,
                        Biography = @Biography,
                        BirthDate = @BirthDate,
                        DeathDate = @DeathDate,
                        IsActive = @IsActive
                           WHERE AuthorId = @AuthorId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một tác giả dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã tác giả (AuthorId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.Authors WHERE AuthorId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra tác giả này có đang được tham chiếu hay không, tức là kiểm tra có sách nào của tác giả này (bảng BookAuthors) hay không.
        /// </summary>
        /// <param name="id">Mã tác giả (AuthorId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookAuthors WHERE AuthorId = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
