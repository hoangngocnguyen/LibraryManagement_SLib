using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến tác giả (Author).
    /// Kiểm tra dữ liệu tác giả trước khi ghi vào kho dữ liệu.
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
        /// Lấy thông tin một tác giả. Trả về null nếu không tìm thấy.
        /// </summary>
        public async Task<Author?> GetAsync(int authorId)
        {
            if (authorId <= 0) return null;
            return await _authorRepository.GetAsync(authorId);
        }

        /// <summary>
        /// Lấy thông tin một tác giả, ném BusinessException nếu không tồn tại.
        /// </summary>
        public async Task<Author> GetRequiredAsync(int authorId)
        {
            if (authorId <= 0)
                throw new BusinessException("Không tìm thấy tác giả.");

            var author = await _authorRepository.GetAsync(authorId);
            if (author == null)
                throw new BusinessException("Không tìm thấy tác giả.");

            return author;
        }

        /// <summary>
        /// Bổ sung tác giả mới. Trả về mã tác giả vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Author data)
        {
            await ValidateAsync(data, excludeId: 0);

            data.AuthorName = data.AuthorName.Trim();
            data.Biography = data.Biography?.Trim();
            data.IsActive = true;
            return await _authorRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin tác giả.
        /// </summary>
        public async Task<bool> UpdateAsync(Author data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.AuthorId <= 0)
                throw new BusinessException("Không tìm thấy tác giả.");

            var existing = await _authorRepository.GetAsync(data.AuthorId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy tác giả.");

            await ValidateAsync(data, excludeId: data.AuthorId);

            existing.AuthorName = data.AuthorName.Trim();
            existing.Biography = data.Biography?.Trim();
            existing.BirthDate = data.BirthDate;
            existing.DeathDate = data.DeathDate;
            return await _authorRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa tác giả. Không cho xóa nếu tác giả đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int authorId)
        {
            if (authorId <= 0)
                throw new BusinessException("Không tìm thấy tác giả.");

            var existing = await _authorRepository.GetAsync(authorId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy tác giả.");

            if (await _authorRepository.InUseAsync(authorId))
                throw new BusinessException("Tác giả đang được sử dụng, không thể xóa.");

            return await _authorRepository.DeleteAsync(authorId);
        }

        /// <summary>
        /// Kiểm tra tác giả có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int authorId)
        {
            if (authorId <= 0) return false;
            return await _authorRepository.InUseAsync(authorId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra dữ liệu tác giả theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(Author data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var name = data.AuthorName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên tác giả.", nameof(data.AuthorName));
            if (name.Length > MaxAuthorNameLength)
                throw new BusinessException($"Tên tác giả tối đa {MaxAuthorNameLength} ký tự.", nameof(data.AuthorName));
            if (await IsNameDuplicatedAsync(name, excludeId))
                throw new BusinessException("Tên tác giả đã tồn tại trong hệ thống.", nameof(data.AuthorName));

            if (data.BirthDate > DateTime.Today)
                throw new BusinessException("Ngày sinh không được là ngày trong tương lai.", nameof(data.BirthDate));
            if (data.DeathDate > DateTime.Today)
                throw new BusinessException("Ngày mất không được là ngày trong tương lai.", nameof(data.DeathDate));
            if (data.DeathDate.HasValue && !data.BirthDate.HasValue)
                throw new BusinessException("Phải nhập ngày sinh trước khi nhập ngày mất.", nameof(data.DeathDate));
            if (data.DeathDate.HasValue && data.BirthDate.HasValue && data.DeathDate.Value.Date <= data.BirthDate.Value.Date)
                throw new BusinessException("Ngày mất phải sau ngày sinh.", nameof(data.DeathDate));
        }

        private async Task<bool> IsNameDuplicatedAsync(string authorName, int excludeId)
        {
            var name = authorName.Trim();
            var authors = await _authorRepository.ListAsync();

            return authors.Any(a =>
                a.AuthorId != excludeId &&
                string.Equals(a.AuthorName?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
