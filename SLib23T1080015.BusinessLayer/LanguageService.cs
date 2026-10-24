using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến ngôn ngữ (Language).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
    /// </summary>
    public class LanguageService
    {
        private const int MaxLanguageCodeLength = 20;
        private const int MaxLanguageNameLength = 255;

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
        /// Lấy thông tin một ngôn ngữ. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<Language?> GetAsync(int languageId)
        {
            ValidateId(languageId);
            return await _languageRepository.GetAsync(languageId);
        }

        /// <summary>
        /// Bổ sung ngôn ngữ mới. Trả về mã ngôn ngữ vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Language data)
        {
            Validate(data);
            await EnsureCodeNotDuplicatedAsync(data.LanguageCode, excludeId: 0);
            await EnsureNameNotDuplicatedAsync(data.LanguageName, excludeId: 0);

            data.LanguageCode = data.LanguageCode.Trim();
            data.LanguageName = data.LanguageName.Trim();
            return await _languageRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin ngôn ngữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Language data)
        {
            Validate(data);
            ValidateId(data.LanguageId);

            var existing = await _languageRepository.GetAsync(data.LanguageId);
            if (existing == null)
                throw new InvalidOperationException("Ngôn ngữ không tồn tại");

            await EnsureCodeNotDuplicatedAsync(data.LanguageCode, excludeId: data.LanguageId);
            await EnsureNameNotDuplicatedAsync(data.LanguageName, excludeId: data.LanguageId);

            data.LanguageCode = data.LanguageCode.Trim();
            data.LanguageName = data.LanguageName.Trim();
            return await _languageRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa ngôn ngữ. Không cho xóa nếu ngôn ngữ đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int languageId)
        {
            ValidateId(languageId);

            var existing = await _languageRepository.GetAsync(languageId);
            if (existing == null)
                throw new InvalidOperationException("Ngôn ngữ không tồn tại");

            if (await _languageRepository.InUseAsync(languageId))
                throw new InvalidOperationException("Ngôn ngữ đang được sử dụng, không thể xóa");

            return await _languageRepository.DeleteAsync(languageId);
        }

        /// <summary>
        /// Kiểm tra ngôn ngữ có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int languageId)
        {
            ValidateId(languageId);
            return await _languageRepository.InUseAsync(languageId);
        }

        #region Private helpers

        private static void ValidateId(int languageId)
        {
            if (languageId <= 0)
                throw new ArgumentException("Mã ngôn ngữ không hợp lệ", nameof(languageId));
        }

        private static void Validate(Language data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu ngôn ngữ không được để trống");

            if (string.IsNullOrWhiteSpace(data.LanguageCode))
                throw new ArgumentException("Mã ngôn ngữ không được để trống", nameof(data));

            if (data.LanguageCode.Trim().Length > MaxLanguageCodeLength)
                throw new ArgumentException(
                    $"Mã ngôn ngữ không được vượt quá {MaxLanguageCodeLength} ký tự", nameof(data));

            if (string.IsNullOrWhiteSpace(data.LanguageName))
                throw new ArgumentException("Tên ngôn ngữ không được để trống", nameof(data));

            if (data.LanguageName.Trim().Length > MaxLanguageNameLength)
                throw new ArgumentException(
                    $"Tên ngôn ngữ không được vượt quá {MaxLanguageNameLength} ký tự", nameof(data));
        }

        private async Task EnsureCodeNotDuplicatedAsync(string languageCode, int excludeId)
        {
            var code = languageCode.Trim();
            var list = await _languageRepository.ListAsync();

            bool duplicated = list.Any(l =>
                l.LanguageId != excludeId &&
                string.Equals(l.LanguageCode?.Trim(), code, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Mã ngôn ngữ đã tồn tại");
        }

        private async Task EnsureNameNotDuplicatedAsync(string languageName, int excludeId)
        {
            var name = languageName.Trim();
            var list = await _languageRepository.ListAsync();

            bool duplicated = list.Any(l =>
                l.LanguageId != excludeId &&
                string.Equals(l.LanguageName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Tên ngôn ngữ đã tồn tại");
        }

        #endregion
    }
}

