using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến ngôn ngữ (Language).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
    /// </summary>
    public class LanguageService
    {
        private const int MaxLanguageCodeLength = 10;
        private const int MaxLanguageNameLength = 100;

        private readonly ILanguageRepository _languageRepository;

        public LanguageService(ILanguageRepository languageRepository)
        {
            _languageRepository = languageRepository
                ?? throw new ArgumentNullException(nameof(languageRepository));
        }

        /// <summary>
        /// Lấy danh sách ngôn ngữ.
        /// </summary>
        public Task<IList<Language>> ListAsync()
        {
            return _languageRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một ngôn ngữ. Trả về null nếu không tồn tại hoặc ID không hợp lệ.
        /// </summary>
        public async Task<Language?> GetAsync(int languageId)
        {
            if (languageId <= 0) return null;
            return await _languageRepository.GetAsync(languageId);
        }

        /// <summary>
        /// Lấy thông tin một ngôn ngữ, ném NotFoundException nếu không tìm thấy.
        /// </summary>
        public async Task<Language> GetRequiredAsync(int languageId)
        {
            if (languageId <= 0)
                throw new NotFoundException("Mã ngôn ngữ không hợp lệ.");

            var language = await _languageRepository.GetAsync(languageId);
            if (language == null)
                throw new NotFoundException("Ngôn ngữ không tồn tại hoặc đã bị xóa.");

            return language;
        }

        /// <summary>
        /// Bổ sung ngôn ngữ mới. Trả về mã ngôn ngữ vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Language data)
        {
            await ValidateAsync(data, excludeId: 0);

            data.LanguageCode = data.LanguageCode.Trim();
            data.LanguageName = data.LanguageName.Trim();
            return await _languageRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin ngôn ngữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Language data)
        {
            if (data == null || data.LanguageId <= 0)
                throw new NotFoundException("Mã ngôn ngữ không hợp lệ.");

            var existing = await _languageRepository.GetAsync(data.LanguageId);
            if (existing == null)
                throw new NotFoundException("Ngôn ngữ không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.LanguageId);

            data.LanguageCode = data.LanguageCode.Trim();
            data.LanguageName = data.LanguageName.Trim();
            return await _languageRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa ngôn ngữ. Không cho xóa nếu ngôn ngữ đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int languageId)
        {
            if (languageId <= 0)
                throw new NotFoundException("Mã ngôn ngữ không hợp lệ.");

            var existing = await _languageRepository.GetAsync(languageId);
            if (existing == null)
                throw new NotFoundException("Ngôn ngữ không tồn tại hoặc đã bị xóa.");

            if (await _languageRepository.InUseAsync(languageId))
                throw new BusinessException("Ngôn ngữ đang được sử dụng, không thể xóa.");

            return await _languageRepository.DeleteAsync(languageId);
        }

        /// <summary>
        /// Kiểm tra ngôn ngữ có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int languageId)
        {
            if (languageId <= 0) return false;
            return await _languageRepository.InUseAsync(languageId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của ngôn ngữ, gom tất cả ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(Language data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu ngôn ngữ không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Mã ngôn ngữ
            errors.Required(data.LanguageCode, nameof(data.LanguageCode), "mã ngôn ngữ")
                  .MaxLength(data.LanguageCode?.Trim(), MaxLanguageCodeLength, nameof(data.LanguageCode), "Mã ngôn ngữ");

            if (!string.IsNullOrWhiteSpace(data.LanguageCode) && data.LanguageCode.Trim().Length <= MaxLanguageCodeLength)
            {
                var codeDuplicated = await IsCodeDuplicatedAsync(data.LanguageCode, excludeId);
                errors.Check(!codeDuplicated, nameof(data.LanguageCode), "Mã ngôn ngữ đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra ô Tên ngôn ngữ
            errors.Required(data.LanguageName, nameof(data.LanguageName), "tên ngôn ngữ")
                  .MaxLength(data.LanguageName?.Trim(), MaxLanguageNameLength, nameof(data.LanguageName), "Tên ngôn ngữ");

            if (!string.IsNullOrWhiteSpace(data.LanguageName) && data.LanguageName.Trim().Length <= MaxLanguageNameLength)
            {
                var nameDuplicated = await IsNameDuplicatedAsync(data.LanguageName, excludeId);
                errors.Check(!nameDuplicated, nameof(data.LanguageName), "Tên ngôn ngữ đã tồn tại trong hệ thống.");
            }

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
        }

        private async Task<bool> IsCodeDuplicatedAsync(string languageCode, int excludeId)
        {
            var code = languageCode.Trim();
            var list = await _languageRepository.ListAsync();

            return list.Any(l =>
                l.LanguageId != excludeId &&
                string.Equals(l.LanguageCode?.Trim(), code, StringComparison.OrdinalIgnoreCase));
        }

        private async Task<bool> IsNameDuplicatedAsync(string languageName, int excludeId)
        {
            var name = languageName.Trim();
            var list = await _languageRepository.ListAsync();

            return list.Any(l =>
                l.LanguageId != excludeId &&
                string.Equals(l.LanguageName?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
