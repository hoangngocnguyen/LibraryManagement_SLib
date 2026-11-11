using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến nhà xuất bản (Publisher).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
    /// </summary>
    public class PublisherService
    {
        private const int MaxPublisherNameLength = 200;
        private const int MaxAddressLength = 300;
        private const int MaxPhoneLength = 20;
        private const int MaxEmailLength = 254;
        private const int MaxWebsiteLength = 300;

        private readonly IPublisherRepository _publisherRepository;

        public PublisherService(IPublisherRepository publisherRepository)
        {
            _publisherRepository = publisherRepository
                ?? throw new ArgumentNullException(nameof(publisherRepository));
        }

        /// <summary>
        /// Lấy danh sách nhà xuất bản.
        /// </summary>
        public Task<IList<Publisher>> ListAsync()
        {
            return _publisherRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một nhà xuất bản. Trả về null nếu không tồn tại hoặc ID không hợp lệ.
        /// </summary>
        public async Task<Publisher?> GetAsync(int publisherId)
        {
            if (publisherId <= 0) return null;
            return await _publisherRepository.GetAsync(publisherId);
        }

        /// <summary>
        /// Lấy thông tin một nhà xuất bản, ném NotFoundException nếu không tìm thấy.
        /// </summary>
        public async Task<Publisher> GetRequiredAsync(int publisherId)
        {
            if (publisherId <= 0)
                throw new NotFoundException("Mã nhà xuất bản không hợp lệ.");

            var publisher = await _publisherRepository.GetAsync(publisherId);
            if (publisher == null)
                throw new NotFoundException("Nhà xuất bản không tồn tại hoặc đã bị xóa.");

            return publisher;
        }

        /// <summary>
        /// Bổ sung nhà xuất bản mới. Trả về mã nhà xuất bản vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Publisher data)
        {
            await ValidateAsync(data, excludeId: 0);

            if (data.CreatedAt == default)
                data.CreatedAt = DateTime.Now;

            TrimData(data);
            return await _publisherRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin nhà xuất bản.
        /// </summary>
        public async Task<bool> UpdateAsync(Publisher data)
        {
            if (data == null || data.PublisherId <= 0)
                throw new NotFoundException("Mã nhà xuất bản không hợp lệ.");

            var existing = await _publisherRepository.GetAsync(data.PublisherId);
            if (existing == null)
                throw new NotFoundException("Nhà xuất bản không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.PublisherId);

            TrimData(data);
            return await _publisherRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa nhà xuất bản. Không cho xóa nếu nhà xuất bản đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int publisherId)
        {
            if (publisherId <= 0)
                throw new NotFoundException("Mã nhà xuất bản không hợp lệ.");

            var existing = await _publisherRepository.GetAsync(publisherId);
            if (existing == null)
                throw new NotFoundException("Nhà xuất bản không tồn tại hoặc đã bị xóa.");

            if (await _publisherRepository.InUseAsync(publisherId))
                throw new BusinessException("Nhà xuất bản đang được sử dụng, không thể xóa.");

            return await _publisherRepository.DeleteAsync(publisherId);
        }

        /// <summary>
        /// Kiểm tra nhà xuất bản có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int publisherId)
        {
            if (publisherId <= 0) return false;
            return await _publisherRepository.InUseAsync(publisherId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của nhà xuất bản, gom tất cả ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(Publisher data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu nhà xuất bản không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Tên nhà xuất bản
            errors.Required(data.PublisherName, nameof(data.PublisherName), "tên nhà xuất bản")
                  .MaxLength(data.PublisherName?.Trim(), MaxPublisherNameLength, nameof(data.PublisherName), "Tên nhà xuất bản");

            if (!string.IsNullOrWhiteSpace(data.PublisherName) && data.PublisherName.Trim().Length <= MaxPublisherNameLength)
            {
                var duplicated = await IsNameDuplicatedAsync(data.PublisherName, excludeId);
                errors.Check(!duplicated, nameof(data.PublisherName), "Tên nhà xuất bản đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra độ dài các ô phụ
            errors.MaxLength(data.Address?.Trim(), MaxAddressLength, nameof(data.Address), "Địa chỉ")
                  .MaxLength(data.Phone?.Trim(), MaxPhoneLength, nameof(data.Phone), "Số điện thoại")
                  .MaxLength(data.Email?.Trim(), MaxEmailLength, nameof(data.Email), "Email")
                  .MaxLength(data.Website?.Trim(), MaxWebsiteLength, nameof(data.Website), "Website");

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
        }

        private static void TrimData(Publisher data)
        {
            data.PublisherName = data.PublisherName.Trim();
            data.Address = data.Address?.Trim();
            data.Phone = data.Phone?.Trim();
            data.Email = data.Email?.Trim();
            data.Website = data.Website?.Trim();
        }

        private async Task<bool> IsNameDuplicatedAsync(string publisherName, int excludeId)
        {
            var name = publisherName.Trim();
            var list = await _publisherRepository.ListAsync();

            return list.Any(p =>
                p.PublisherId != excludeId &&
                string.Equals(p.PublisherName?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
