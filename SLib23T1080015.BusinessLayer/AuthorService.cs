using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến tác giả (Author).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
    /// </summary>
    public class AuthorService
    {
        private const int MaxAuthorNameLength = 255;

        private readonly IAuthorRepository _authorRepository;

        public AuthorService(IAuthorRepository authorRepository)
        {
            _authorRepository = authorRepository
                ?? throw new ArgumentNullException(nameof(authorRepository));
        }

        /// <summary>
        /// Lấy danh sách tác giả.
        /// </summary>
        public async Task<IList<Author>> ListAsync()
        {
            return await _authorRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một tác giả. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<Author?> GetAsync(int authorId)
        {
            ValidateId(authorId);
            return await _authorRepository.GetAsync(authorId);
        }

        /// <summary>
        /// Bổ sung tác giả mới. Trả về mã tác giả vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Author data)
        {
            Validate(data);
            await EnsureNameNotDuplicatedAsync(data.AuthorName, excludeId: 0);

            data.AuthorName = data.AuthorName.Trim();
            return await _authorRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin tác giả.
        /// </summary>
        public async Task<bool> UpdateAsync(Author data)
        {
            Validate(data);
            ValidateId(data.AuthorId);

            var existing = await _authorRepository.GetAsync(data.AuthorId);
            if (existing == null)
                throw new InvalidOperationException("Tác giả không tồn tại");

            await EnsureNameNotDuplicatedAsync(data.AuthorName, excludeId: data.AuthorId);

            data.AuthorName = data.AuthorName.Trim();
            return await _authorRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa tác giả. Không cho xóa nếu tác giả đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int authorId)
        {
            ValidateId(authorId);

            var existing = await _authorRepository.GetAsync(authorId);
            if (existing == null)
                throw new InvalidOperationException("Tác giả không tồn tại");

            if (await _authorRepository.InUseAsync(authorId))
                throw new InvalidOperationException("Tác giả đang được sử dụng, không thể xóa");

            return await _authorRepository.DeleteAsync(authorId);
        }

        /// <summary>
        /// Kiểm tra tác giả có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int authorId)
        {
            ValidateId(authorId);
            return await _authorRepository.InUseAsync(authorId);
        }

        #region Private helpers

        private static void ValidateId(int authorId)
        {
            if (authorId <= 0)
                throw new ArgumentException("Mã tác giả không hợp lệ", nameof(authorId));
        }

        private static void Validate(Author data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu tác giả không được để trống");

            if (string.IsNullOrWhiteSpace(data.AuthorName))
                throw new ArgumentException("Tên tác giả không được để trống", nameof(data));

            if (data.AuthorName.Trim().Length > MaxAuthorNameLength)
                throw new ArgumentException(
                    $"Tên tác giả không được vượt quá {MaxAuthorNameLength} ký tự", nameof(data));

            // Kiểm tra ngày sinh
            if (data.BirthDate.HasValue)
            {
                if (data.BirthDate.Value.Year < 1000)
                    throw new ArgumentException(
                        "Ngày sinh không hợp lệ (năm phải từ 1000 trở lên)", nameof(data));

                if (data.BirthDate.Value.Date > DateTime.Today)
                    throw new ArgumentException(
                        "Ngày sinh không được là ngày trong tương lai", nameof(data));
            }

            // Kiểm tra ngày mất
            if (data.DeathDate.HasValue)
            {
                if (!data.BirthDate.HasValue)
                    throw new ArgumentException(
                        "Phải nhập ngày sinh trước khi nhập ngày mất", nameof(data));

                if (data.DeathDate.Value.Date > DateTime.Today)
                    throw new ArgumentException(
                        "Ngày mất không được là ngày trong tương lai", nameof(data));

                if (data.DeathDate.Value.Date <= data.BirthDate!.Value.Date)
                    throw new ArgumentException(
                        "Ngày mất phải sau ngày sinh", nameof(data));
            }
        }

        private async Task EnsureNameNotDuplicatedAsync(string authorName, int excludeId)
        {
            var name = authorName.Trim();
            var authors = await _authorRepository.ListAsync();

            bool duplicated = authors.Any(a =>
                a.AuthorId != excludeId &&
                string.Equals(a.AuthorName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Tên tác giả đã tồn tại");
        }

        #endregion
    }
}