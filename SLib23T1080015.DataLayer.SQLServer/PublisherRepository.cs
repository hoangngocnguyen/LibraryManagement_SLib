using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Publishers (nhà xuất bản) bằng Dapper.
    /// </summary>
    public class PublisherRepository : IPublisherRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public PublisherRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ nhà xuất bản, sắp xếp theo PublisherName.
        /// </summary>
        /// <returns>Danh sách nhà xuất bản; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<Publisher>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Publishers ORDER BY PublisherName";
            var data = await connection.QueryAsync<Publisher>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một nhà xuất bản dựa vào mã.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản (PublisherId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Publisher?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Publishers WHERE PublisherId = @id";
            return await connection.QueryFirstOrDefaultAsync<Publisher>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một nhà xuất bản mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (PublisherId do CSDL tự sinh).</param>
        /// <returns>Mã (PublisherId) vừa được sinh.</returns>
        public async Task<int> AddAsync(Publisher data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Publishers(PublisherName, Address, Phone, Email, Website, IsActive)
                           VALUES (@PublisherName, @Address, @Phone, @Email, @Website, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một nhà xuất bản, xác định bởi PublisherId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(Publisher data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Publishers
                           SET PublisherName = @PublisherName,
                        Address = @Address,
                        Phone = @Phone,
                        Email = @Email,
                        Website = @Website,
                        IsActive = @IsActive
                           WHERE PublisherId = @PublisherId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một nhà xuất bản dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản (PublisherId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.Publishers WHERE PublisherId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra nhà xuất bản này có đang được tham chiếu hay không, tức là kiểm tra có đầu sách nào của nhà xuất bản này (bảng Books) hay không.
        /// </summary>
        /// <param name="id">Mã nhà xuất bản (PublisherId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Books WHERE PublisherId = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
