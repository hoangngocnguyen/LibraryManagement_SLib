using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Languages (ngôn ngữ) bằng Dapper.
    /// </summary>
    public class LanguageRepository : ILanguageRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public LanguageRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ ngôn ngữ, sắp xếp theo LanguageName.
        /// </summary>
        /// <returns>Danh sách ngôn ngữ; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<Language>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Languages ORDER BY LanguageName";
            var data = await connection.QueryAsync<Language>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một ngôn ngữ dựa vào mã.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ (LanguageId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Language?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Languages WHERE LanguageId = @id";
            return await connection.QueryFirstOrDefaultAsync<Language>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một ngôn ngữ mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (LanguageId do CSDL tự sinh).</param>
        /// <returns>Mã (LanguageId) vừa được sinh.</returns>
        public async Task<int> AddAsync(Language data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Languages(LanguageCode, LanguageName, IsActive)
                           VALUES (@LanguageCode, @LanguageName, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một ngôn ngữ, xác định bởi LanguageId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(Language data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Languages
                           SET LanguageCode = @LanguageCode,
                        LanguageName = @LanguageName,
                        IsActive = @IsActive
                           WHERE LanguageId = @LanguageId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một ngôn ngữ dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ (LanguageId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.Languages WHERE LanguageId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra ngôn ngữ này có đang được tham chiếu hay không, tức là kiểm tra có đầu sách nào dùng ngôn ngữ này (bảng Books) hay không.
        /// </summary>
        /// <param name="id">Mã ngôn ngữ (LanguageId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Books WHERE LanguageId = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
