using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Categories (thể loại) bằng Dapper.
    /// </summary>
    public class CategoryRepository : ICategoryRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public CategoryRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ thể loại, sắp xếp theo CategoryName.
        /// </summary>
        /// <returns>Danh sách thể loại; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<Category>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Categories ORDER BY CategoryName";
            var data = await connection.QueryAsync<Category>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một thể loại dựa vào mã.
        /// </summary>
        /// <param name="id">Mã thể loại (CategoryId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Category?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Categories WHERE CategoryId = @id";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một thể loại mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (CategoryId do CSDL tự sinh).</param>
        /// <returns>Mã (CategoryId) vừa được sinh.</returns>
        public async Task<int> AddAsync(Category data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Categories(CategoryName, ParentCategoryId, Description, IsActive)
                           VALUES (@CategoryName, @ParentCategoryId, @Description, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một thể loại, xác định bởi CategoryId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Categories
                           SET CategoryName = @CategoryName,
                        ParentCategoryId = @ParentCategoryId,
                        Description = @Description,
                        IsActive = @IsActive
                           WHERE CategoryId = @CategoryId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một thể loại dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã thể loại (CategoryId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.Categories WHERE CategoryId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra thể loại này có đang được tham chiếu hay không, tức là kiểm tra có sách nào thuộc thể loại này (bảng BookCategories) hoặc có thể loại con nào (cột ParentCategoryId) hay không.
        /// </summary>
        /// <param name="id">Mã thể loại (CategoryId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCategories WHERE CategoryId = @id)
                           OR EXISTS(SELECT 1 FROM dbo.Categories WHERE ParentCategoryId = @id)
                        THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
