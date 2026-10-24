using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng Locations (vị trí lưu trữ) bằng Dapper.
    /// </summary>
    public class LocationRepository : ILocationRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public LocationRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ vị trí lưu trữ, sắp xếp theo LocationName.
        /// </summary>
        /// <returns>Danh sách vị trí lưu trữ; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<Location>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Locations ORDER BY LocationName";
            var data = await connection.QueryAsync<Location>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một vị trí lưu trữ dựa vào mã.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ (LocationId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<Location?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.Locations WHERE LocationId = @id";
            return await connection.QueryFirstOrDefaultAsync<Location>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một vị trí lưu trữ mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (LocationId do CSDL tự sinh).</param>
        /// <returns>Mã (LocationId) vừa được sinh.</returns>
        public async Task<int> AddAsync(Location data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.Locations(LocationCode, LocationName, Floor, Room, Shelf, Description, IsActive)
                           VALUES (@LocationCode, @LocationName, @Floor, @Room, @Shelf, @Description, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một vị trí lưu trữ, xác định bởi LocationId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(Location data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.Locations
                           SET LocationCode = @LocationCode,
                        LocationName = @LocationName,
                        Floor = @Floor,
                        Room = @Room,
                        Shelf = @Shelf,
                        Description = @Description,
                        IsActive = @IsActive
                           WHERE LocationId = @LocationId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một vị trí lưu trữ dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ (LocationId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.Locations WHERE LocationId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra vị trí lưu trữ này có đang được tham chiếu hay không, tức là kiểm tra có bản sao sách nào đang đặt tại vị trí này (bảng BookCopies) hay không.
        /// </summary>
        /// <param name="id">Mã vị trí lưu trữ (LocationId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.BookCopies WHERE LocationId = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
