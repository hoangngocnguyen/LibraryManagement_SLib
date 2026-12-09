using Dapper;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.DataLayer.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu trên bảng MemberTypes (loại bạn đọc) bằng Dapper.
    /// </summary>
    public class MemberTypeRepository : IMemberTypeRepository
    {
        private readonly DbHelper _dbHelper;

        /// <summary>
        /// Khởi tạo repository.
        /// </summary>
        /// <param name="dbHelper">Đối tượng cung cấp kết nối đến cơ sở dữ liệu.</param>
        public MemberTypeRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        /// <summary>
        /// Lấy danh sách toàn bộ loại bạn đọc, sắp xếp theo TypeName.
        /// </summary>
        /// <returns>Danh sách loại bạn đọc; danh sách rỗng nếu chưa có dữ liệu.</returns>
        public async Task<IList<MemberType>> ListAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.MemberTypes ORDER BY TypeName";
            var data = await connection.QueryAsync<MemberType>(sql);
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một loại bạn đọc dựa vào mã.
        /// </summary>
        /// <param name="id">Mã loại bạn đọc (MemberTypeId).</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        public async Task<MemberType?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT * FROM dbo.MemberTypes WHERE MemberTypeId = @id";
            return await connection.QueryFirstOrDefaultAsync<MemberType>(sql, new { id });
        }

        /// <summary>
        /// Bổ sung một loại bạn đọc mới.
        /// </summary>
        /// <param name="data">Dữ liệu cần bổ sung (MemberTypeId do CSDL tự sinh).</param>
        /// <returns>Mã (MemberTypeId) vừa được sinh.</returns>
        public async Task<int> AddAsync(MemberType data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"INSERT INTO dbo.MemberTypes(TypeName, MaxActiveLoans, LoanPeriodDays, MaxRenewals, RenewalDays, AllowDuplicateBook, IsActive)
                           VALUES (@TypeName, @MaxActiveLoans, @LoanPeriodDays, @MaxRenewals, @RenewalDays, @AllowDuplicateBook, @IsActive);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin một loại bạn đọc, xác định bởi MemberTypeId trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"UPDATE dbo.MemberTypes
                           SET TypeName = @TypeName,
                        MaxActiveLoans = @MaxActiveLoans,
                        LoanPeriodDays = @LoanPeriodDays,
                        MaxRenewals = @MaxRenewals,
                        RenewalDays = @RenewalDays,
                        AllowDuplicateBook = @AllowDuplicateBook,
                        IsActive = @IsActive
                           WHERE MemberTypeId = @MemberTypeId";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        /// <summary>
        /// Xóa một loại bạn đọc dựa vào mã. Nên gọi <see cref="InUseAsync(int)"/> trước để tránh lỗi khóa ngoại.
        /// </summary>
        /// <param name="id">Mã loại bạn đọc (MemberTypeId).</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"DELETE FROM dbo.MemberTypes WHERE MemberTypeId = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        /// <summary>
        /// Kiểm tra loại bạn đọc này có đang được tham chiếu hay không, tức là kiểm tra có bạn đọc nào thuộc loại này (bảng Members) hay không.
        /// </summary>
        /// <param name="id">Mã loại bạn đọc (MemberTypeId).</param>
        /// <returns><c>true</c> nếu đang được tham chiếu; ngược lại <c>false</c>.</returns>
        public async Task<bool> InUseAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Members WHERE MemberTypeId = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }
    }
}
