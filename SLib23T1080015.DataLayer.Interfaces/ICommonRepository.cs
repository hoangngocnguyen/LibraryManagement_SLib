using System.Collections.Generic;
using System.Threading.Tasks;

namespace SLib23T1080015.DataLayer.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu chung trên các bảng danh mục đơn giản
    /// (Authors, Languages, Publishers, Categories, Locations, MemberTypes).
    /// Mỗi bảng có khóa chính là một số nguyên tự tăng.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu (Entity) của bảng cần xử lý.</typeparam>
    public interface ICommonRepository<T> where T : class
    {
        /// <summary>
        /// Lấy danh sách toàn bộ dữ liệu của bảng.
        /// </summary>
        /// <returns>Danh sách các bản ghi; danh sách rỗng nếu bảng chưa có dữ liệu.</returns>
        Task<IList<T>> ListAsync();

        /// <summary>
        /// Lấy thông tin của một bản ghi dựa vào mã (id).
        /// </summary>
        /// <param name="id">Mã (khóa chính) của bản ghi cần lấy.</param>
        /// <returns>Bản ghi tìm được; <c>null</c> nếu không tồn tại.</returns>
        Task<T?> GetAsync(int id);

        /// <summary>
        /// Bổ sung một bản ghi mới vào bảng.
        /// </summary>
        /// <param name="data">Dữ liệu của bản ghi cần bổ sung.</param>
        /// <returns>Mã (id) của bản ghi vừa được bổ sung.</returns>
        Task<int> AddAsync(T data);

        /// <summary>
        /// Cập nhật thông tin của một bản ghi. Bản ghi cần cập nhật được xác định bởi mã (khóa chính) trong <paramref name="data"/>.
        /// </summary>
        /// <param name="data">Dữ liệu mới của bản ghi.</param>
        /// <returns><c>true</c> nếu cập nhật thành công; <c>false</c> nếu không có bản ghi nào được cập nhật.</returns>
        Task<bool> UpdateAsync(T data);

        /// <summary>
        /// Xóa một bản ghi dựa vào mã (id).
        /// </summary>
        /// <param name="id">Mã (khóa chính) của bản ghi cần xóa.</param>
        /// <returns><c>true</c> nếu xóa thành công; <c>false</c> nếu không có bản ghi nào bị xóa.</returns>
        Task<bool> DeleteAsync(int id);

        /// <summary>
        /// Kiểm tra xem một bản ghi có đang được dữ liệu ở bảng khác tham chiếu đến hay không.
        /// Dùng để quyết định có được phép xóa bản ghi hay không.
        /// </summary>
        /// <param name="id">Mã (khóa chính) của bản ghi cần kiểm tra.</param>
        /// <returns><c>true</c> nếu bản ghi đang được tham chiếu; <c>false</c> nếu không có dữ liệu liên quan.</returns>
        Task<bool> InUseAsync(int id);
    }
}
