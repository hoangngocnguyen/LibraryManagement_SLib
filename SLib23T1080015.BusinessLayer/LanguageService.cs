using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến ngôn ngữ (Language).
    /// Kiểm tra dữ liệu ngôn ngữ trước khi ghi vào kho dữ liệu.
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
        public async Task<IList<Language>> ListAsync()
        {
            return await _languageRepository.ListAsync();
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
        /// Lấy thông tin một ngôn ngữ, ném BusinessException nếu không tìm thấy.
        /// </summary>
        public async Task<Language> GetRequiredAsync(int languageId)
        {
            if (languageId <= 0)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

            var language = await _languageRepository.GetAsync(languageId);
            if (language == null)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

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
            data.IsActive = true;
            return await _languageRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin ngôn ngữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Language data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.LanguageId <= 0)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

            var existing = await _languageRepository.GetAsync(data.LanguageId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

            await ValidateAsync(data, excludeId: data.LanguageId);

            existing.LanguageCode = data.LanguageCode.Trim();
            existing.LanguageName = data.LanguageName.Trim();
            return await _languageRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa ngôn ngữ. Không cho xóa nếu ngôn ngữ đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int languageId)
        {
            if (languageId <= 0)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

            var existing = await _languageRepository.GetAsync(languageId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy ngôn ngữ.");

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
        /// Kiểm tra dữ liệu ngôn ngữ theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(Language data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var code = data.LanguageCode?.Trim();
            if (string.IsNullOrEmpty(code))
                throw new BusinessException("Vui lòng nhập mã ngôn ngữ.", nameof(data.LanguageCode));
            if (code.Length > MaxLanguageCodeLength)
                throw new BusinessException($"Mã ngôn ngữ tối đa {MaxLanguageCodeLength} ký tự.", nameof(data.LanguageCode));
            if (await IsCodeDuplicatedAsync(code, excludeId))
                throw new BusinessException("Mã ngôn ngữ đã tồn tại trong hệ thống.", nameof(data.LanguageCode));

            var name = data.LanguageName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên ngôn ngữ.", nameof(data.LanguageName));
            if (name.Length > MaxLanguageNameLength)
                throw new BusinessException($"Tên ngôn ngữ tối đa {MaxLanguageNameLength} ký tự.", nameof(data.LanguageName));
            if (await IsNameDuplicatedAsync(name, excludeId))
                throw new BusinessException("Tên ngôn ngữ đã tồn tại trong hệ thống.", nameof(data.LanguageName));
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
