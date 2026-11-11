using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến tác giả (Author).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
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
                throw new NotFoundException("Mã tác giả không hợp lệ.");

            var author = await _authorRepository.GetAsync(authorId);
            if (author == null)
                throw new NotFoundException("Tác giả không tồn tại hoặc đã bị xóa.");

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
            return await _authorRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin tác giả.
        /// </summary>
        public async Task<bool> UpdateAsync(Author data)
        {
            if (data == null || data.AuthorId <= 0)
                throw new NotFoundException("Mã tác giả không hợp lệ.");

            var existing = await _authorRepository.GetAsync(data.AuthorId);
            if (existing == null)
                throw new NotFoundException("Tác giả không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.AuthorId);

            data.AuthorName = data.AuthorName.Trim();
            data.Biography = data.Biography?.Trim();
            return await _authorRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa tác giả. Không cho xóa nếu tác giả đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int authorId)
        {
            if (authorId <= 0)
                throw new NotFoundException("Mã tác giả không hợp lệ.");

            var existing = await _authorRepository.GetAsync(authorId);
            if (existing == null)
                throw new NotFoundException("Tác giả không tồn tại hoặc đã bị xóa.");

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
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của tác giả, gom tất cả các ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(Author data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu tác giả không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Tên tác giả: bắt buộc, độ dài tối đa
            errors.Required(data.AuthorName, nameof(data.AuthorName), "tên tác giả")
                  .MaxLength(data.AuthorName?.Trim(), MaxAuthorNameLength, nameof(data.AuthorName), "Tên tác giả");

            // Kiểm tra trùng tên từ CSDL (nếu tên không trống và không quá độ dài)
            if (!string.IsNullOrWhiteSpace(data.AuthorName) && data.AuthorName.Trim().Length <= MaxAuthorNameLength)
            {
                var duplicated = await IsNameDuplicatedAsync(data.AuthorName, excludeId);
                errors.Check(!duplicated, nameof(data.AuthorName), "Tên tác giả đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra ô Ngày sinh
            if (data.BirthDate.HasValue)
            {
                errors.Check(data.BirthDate.Value.Year >= 1000, nameof(data.BirthDate), "Ngày sinh không hợp lệ (năm phải từ 1000 trở lên).");
                errors.Check(data.BirthDate.Value.Date <= DateTime.Today, nameof(data.BirthDate), "Ngày sinh không được là ngày trong tương lai.");
            }

            // 3. Kiểm tra ô Ngày mất
            if (data.DeathDate.HasValue)
            {
                errors.Check(data.BirthDate.HasValue, nameof(data.DeathDate), "Phải nhập ngày sinh trước khi nhập ngày mất.");
                errors.Check(data.DeathDate.Value.Date <= DateTime.Today, nameof(data.DeathDate), "Ngày mất không được là ngày trong tương lai.");

                if (data.BirthDate.HasValue)
                {
                    errors.Check(data.DeathDate.Value.Date > data.BirthDate.Value.Date, nameof(data.DeathDate), "Ngày mất phải sau ngày sinh.");
                }
            }

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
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
