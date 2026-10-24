using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến nhà xuất bản (Publisher).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
    /// </summary>
    public class PublisherService
    {
        private const int MaxPublisherNameLength = 255;
        private const int MaxAddressLength = 255;
        private const int MaxPhoneLength = 50;
        private const int MaxEmailLength = 100;
        private const int MaxWebsiteLength = 255;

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
        /// Lấy thông tin một nhà xuất bản. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<Publisher?> GetAsync(int publisherId)
        {
            ValidateId(publisherId);
            return await _publisherRepository.GetAsync(publisherId);
        }

        /// <summary>
        /// Bổ sung nhà xuất bản mới. Trả về mã nhà xuất bản vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Publisher data)
        {
            Validate(data);
            await EnsureNameNotDuplicatedAsync(data.PublisherName, excludeId: 0);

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
            Validate(data);
            ValidateId(data.PublisherId);

            var existing = await _publisherRepository.GetAsync(data.PublisherId);
            if (existing == null)
                throw new InvalidOperationException("Nhà xuất bản không tồn tại");

            await EnsureNameNotDuplicatedAsync(data.PublisherName, excludeId: data.PublisherId);

            TrimData(data);
            return await _publisherRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa nhà xuất bản. Không cho xóa nếu nhà xuất bản đang được sử dụng (đã gắn với sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int publisherId)
        {
            ValidateId(publisherId);

            var existing = await _publisherRepository.GetAsync(publisherId);
            if (existing == null)
                throw new InvalidOperationException("Nhà xuất bản không tồn tại");

            if (await _publisherRepository.InUseAsync(publisherId))
                throw new InvalidOperationException("Nhà xuất bản đang được sử dụng, không thể xóa");

            return await _publisherRepository.DeleteAsync(publisherId);
        }

        /// <summary>
        /// Kiểm tra nhà xuất bản có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int publisherId)
        {
            ValidateId(publisherId);
            return await _publisherRepository.InUseAsync(publisherId);
        }

        #region Private helpers

        private static void ValidateId(int publisherId)
        {
            if (publisherId <= 0)
                throw new ArgumentException("Mã nhà xuất bản không hợp lệ", nameof(publisherId));
        }

        private static void Validate(Publisher data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu nhà xuất bản không được để trống");

            if (string.IsNullOrWhiteSpace(data.PublisherName))
                throw new ArgumentException("Tên nhà xuất bản không được để trống", nameof(data));

            if (data.PublisherName.Trim().Length > MaxPublisherNameLength)
                throw new ArgumentException(
                    $"Tên nhà xuất bản không được vượt quá {MaxPublisherNameLength} ký tự", nameof(data));

            if (data.Address != null && data.Address.Trim().Length > MaxAddressLength)
                throw new ArgumentException($"Địa chỉ không được vượt quá {MaxAddressLength} ký tự", nameof(data));

            if (data.Phone != null && data.Phone.Trim().Length > MaxPhoneLength)
                throw new ArgumentException($"Số điện thoại không được vượt quá {MaxPhoneLength} ký tự", nameof(data));

            if (data.Email != null && data.Email.Trim().Length > MaxEmailLength)
                throw new ArgumentException($"Email không được vượt quá {MaxEmailLength} ký tự", nameof(data));

            if (data.Website != null && data.Website.Trim().Length > MaxWebsiteLength)
                throw new ArgumentException($"Website không được vượt quá {MaxWebsiteLength} ký tự", nameof(data));
        }

        private static void TrimData(Publisher data)
        {
            data.PublisherName = data.PublisherName.Trim();
            data.Address = data.Address?.Trim();
            data.Phone = data.Phone?.Trim();
            data.Email = data.Email?.Trim();
            data.Website = data.Website?.Trim();
        }

        private async Task EnsureNameNotDuplicatedAsync(string publisherName, int excludeId)
        {
            var name = publisherName.Trim();
            var list = await _publisherRepository.ListAsync();

            bool duplicated = list.Any(p =>
                p.PublisherId != excludeId &&
                string.Equals(p.PublisherName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Tên nhà xuất bản đã tồn tại");
        }

        #endregion
    }
}

