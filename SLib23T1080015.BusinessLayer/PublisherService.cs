using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến nhà xuất bản (Publisher).
    /// Kiểm tra dữ liệu nhà xuất bản trước khi ghi vào kho dữ liệu.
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
        public async Task<IList<Publisher>> ListAsync()
        {
            return await _publisherRepository.ListAsync();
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
        /// Lấy thông tin một nhà xuất bản, ném BusinessException nếu không tìm thấy.
        /// </summary>
        public async Task<Publisher> GetRequiredAsync(int publisherId)
        {
            if (publisherId <= 0)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

            var publisher = await _publisherRepository.GetAsync(publisherId);
            if (publisher == null)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

            return publisher;
        }

        /// <summary>
        /// Bổ sung nhà xuất bản mới. Trả về mã nhà xuất bản vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Publisher data)
        {
            await ValidateAsync(data, excludeId: 0);

            TrimData(data);
            data.IsActive = true;
            if (data.CreatedAt == default)
                data.CreatedAt = DateTime.Now;

            return await _publisherRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin nhà xuất bản.
        /// </summary>
        public async Task<bool> UpdateAsync(Publisher data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.PublisherId <= 0)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

            var existing = await _publisherRepository.GetAsync(data.PublisherId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

            await ValidateAsync(data, excludeId: data.PublisherId);

            existing.PublisherName = data.PublisherName.Trim();
            existing.Address = data.Address?.Trim();
            existing.Phone = data.Phone?.Trim();
            existing.Email = data.Email?.Trim();
            existing.Website = data.Website?.Trim();
            return await _publisherRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa nhà xuất bản. Không cho xóa nếu nhà xuất bản đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int publisherId)
        {
            if (publisherId <= 0)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

            var existing = await _publisherRepository.GetAsync(publisherId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy nhà xuất bản.");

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
        /// Kiểm tra dữ liệu nhà xuất bản theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(Publisher data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var name = data.PublisherName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên nhà xuất bản.", nameof(data.PublisherName));
            if (name.Length > MaxPublisherNameLength)
                throw new BusinessException($"Tên nhà xuất bản tối đa {MaxPublisherNameLength} ký tự.", nameof(data.PublisherName));
            if (await IsNameDuplicatedAsync(name, excludeId))
                throw new BusinessException("Tên nhà xuất bản đã tồn tại trong hệ thống.", nameof(data.PublisherName));

            if (data.Address?.Trim().Length > MaxAddressLength)
                throw new BusinessException($"Địa chỉ tối đa {MaxAddressLength} ký tự.", nameof(data.Address));
            if (data.Phone?.Trim().Length > MaxPhoneLength)
                throw new BusinessException($"Số điện thoại tối đa {MaxPhoneLength} ký tự.", nameof(data.Phone));
            if (data.Email?.Trim().Length > MaxEmailLength)
                throw new BusinessException($"Email tối đa {MaxEmailLength} ký tự.", nameof(data.Email));
            if (data.Website?.Trim().Length > MaxWebsiteLength)
                throw new BusinessException($"Website tối đa {MaxWebsiteLength} ký tự.", nameof(data.Website));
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
