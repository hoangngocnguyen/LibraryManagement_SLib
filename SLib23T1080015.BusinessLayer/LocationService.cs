using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến vị trí lưu trữ (Location).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
    /// </summary>
    public class LocationService
    {
        private const int MaxLocationCodeLength = 50;
        private const int MaxLocationNameLength = 255;
        private const int MaxFloorLength = 50;
        private const int MaxRoomLength = 50;
        private const int MaxShelfLength = 50;

        private readonly ILocationRepository _locationRepository;

        public LocationService(ILocationRepository locationRepository)
        {
            _locationRepository = locationRepository
                ?? throw new ArgumentNullException(nameof(locationRepository));
        }

        /// <summary>
        /// Lấy danh sách vị trí lưu trữ.
        /// </summary>
        public async Task<IList<Location>> ListAsync()
        {
            return await _locationRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một vị trí lưu trữ. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<Location?> GetAsync(int locationId)
        {
            ValidateId(locationId);
            return await _locationRepository.GetAsync(locationId);
        }

        /// <summary>
        /// Bổ sung vị trí lưu trữ mới. Trả về mã vị trí vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Location data)
        {
            Validate(data);
            await EnsureCodeNotDuplicatedAsync(data.LocationCode, excludeId: 0);

            TrimData(data);
            return await _locationRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin vị trí lưu trữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Location data)
        {
            Validate(data);
            ValidateId(data.LocationId);

            var existing = await _locationRepository.GetAsync(data.LocationId);
            if (existing == null)
                throw new InvalidOperationException("Vị trí lưu trữ không tồn tại");

            await EnsureCodeNotDuplicatedAsync(data.LocationCode, excludeId: data.LocationId);

            TrimData(data);
            return await _locationRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa vị trí lưu trữ. Không cho xóa nếu vị trí đang được sử dụng (đã gắn với bản sao sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int locationId)
        {
            ValidateId(locationId);

            var existing = await _locationRepository.GetAsync(locationId);
            if (existing == null)
                throw new InvalidOperationException("Vị trí lưu trữ không tồn tại");

            if (await _locationRepository.InUseAsync(locationId))
                throw new InvalidOperationException("Vị trí lưu trữ đang được sử dụng, không thể xóa");

            return await _locationRepository.DeleteAsync(locationId);
        }

        /// <summary>
        /// Kiểm tra vị trí lưu trữ có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int locationId)
        {
            ValidateId(locationId);
            return await _locationRepository.InUseAsync(locationId);
        }

        #region Private helpers

        private static void ValidateId(int locationId)
        {
            if (locationId <= 0)
                throw new ArgumentException("Mã vị trí lưu trữ không hợp lệ", nameof(locationId));
        }

        private static void Validate(Location data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu vị trí lưu trữ không được để trống");

            if (string.IsNullOrWhiteSpace(data.LocationCode))
                throw new ArgumentException("Mã vị trí không được để trống", nameof(data));

            if (data.LocationCode.Trim().Length > MaxLocationCodeLength)
                throw new ArgumentException(
                    $"Mã vị trí không được vượt quá {MaxLocationCodeLength} ký tự", nameof(data));

            if (string.IsNullOrWhiteSpace(data.LocationName))
                throw new ArgumentException("Tên vị trí không được để trống", nameof(data));

            if (data.LocationName.Trim().Length > MaxLocationNameLength)
                throw new ArgumentException(
                    $"Tên vị trí không được vượt quá {MaxLocationNameLength} ký tự", nameof(data));

            if (data.Floor != null && data.Floor.Trim().Length > MaxFloorLength)
                throw new ArgumentException($"Tầng không được vượt quá {MaxFloorLength} ký tự", nameof(data));

            if (data.Room != null && data.Room.Trim().Length > MaxRoomLength)
                throw new ArgumentException($"Phòng không được vượt quá {MaxRoomLength} ký tự", nameof(data));

            if (data.Shelf != null && data.Shelf.Trim().Length > MaxShelfLength)
                throw new ArgumentException($"Kệ không được vượt quá {MaxShelfLength} ký tự", nameof(data));
        }

        private static void TrimData(Location data)
        {
            data.LocationCode = data.LocationCode.Trim();
            data.LocationName = data.LocationName.Trim();
            data.Floor = data.Floor?.Trim();
            data.Room = data.Room?.Trim();
            data.Shelf = data.Shelf?.Trim();
            data.Description = data.Description?.Trim();
        }

        private async Task EnsureCodeNotDuplicatedAsync(string locationCode, int excludeId)
        {
            var code = locationCode.Trim();
            var list = await _locationRepository.ListAsync();

            bool duplicated = list.Any(l =>
                l.LocationId != excludeId &&
                string.Equals(l.LocationCode?.Trim(), code, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Mã vị trí đã tồn tại");
        }

        #endregion
    }
}

