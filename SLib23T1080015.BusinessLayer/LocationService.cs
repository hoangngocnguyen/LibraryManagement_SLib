using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến vị trí lưu trữ (Location).
    /// Kiểm tra dữ liệu vị trí lưu trữ trước khi ghi vào kho dữ liệu.
    /// </summary>
    public class LocationService
    {
        private const int MaxLocationCodeLength = 30;
        private const int MaxLocationNameLength = 150;
        private const int MaxFloorLength = 30;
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
        /// Lấy thông tin một vị trí lưu trữ. Trả về null nếu không tồn tại hoặc ID không hợp lệ.
        /// </summary>
        public async Task<Location?> GetAsync(int locationId)
        {
            if (locationId <= 0) return null;
            return await _locationRepository.GetAsync(locationId);
        }

        /// <summary>
        /// Lấy thông tin một vị trí lưu trữ, ném BusinessException nếu không tìm thấy.
        /// </summary>
        public async Task<Location> GetRequiredAsync(int locationId)
        {
            if (locationId <= 0)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            var location = await _locationRepository.GetAsync(locationId);
            if (location == null)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            return location;
        }

        /// <summary>
        /// Bổ sung vị trí lưu trữ mới. Trả về mã vị trí vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Location data)
        {
            await ValidateAsync(data, excludeId: 0);

            TrimData(data);
            data.IsActive = true;
            return await _locationRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin vị trí lưu trữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Location data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.LocationId <= 0)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            var existing = await _locationRepository.GetAsync(data.LocationId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            await ValidateAsync(data, excludeId: data.LocationId);

            existing.LocationCode = data.LocationCode.Trim();
            existing.LocationName = data.LocationName.Trim();
            existing.Floor = data.Floor?.Trim();
            existing.Room = data.Room?.Trim();
            existing.Shelf = data.Shelf?.Trim();
            existing.Description = data.Description?.Trim();
            return await _locationRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa vị trí lưu trữ. Không cho xóa nếu vị trí đang được sử dụng (đã gắn với bản sao sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int locationId)
        {
            if (locationId <= 0)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            var existing = await _locationRepository.GetAsync(locationId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy vị trí lưu trữ.");

            if (await _locationRepository.InUseAsync(locationId))
                throw new BusinessException("Vị trí lưu trữ đang được sử dụng, không thể xóa.");

            return await _locationRepository.DeleteAsync(locationId);
        }

        /// <summary>
        /// Kiểm tra vị trí lưu trữ có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int locationId)
        {
            if (locationId <= 0) return false;
            return await _locationRepository.InUseAsync(locationId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra dữ liệu vị trí lưu trữ theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(Location data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var code = data.LocationCode?.Trim();
            if (string.IsNullOrEmpty(code))
                throw new BusinessException("Vui lòng nhập mã vị trí.", nameof(data.LocationCode));
            if (code.Length > MaxLocationCodeLength)
                throw new BusinessException($"Mã vị trí tối đa {MaxLocationCodeLength} ký tự.", nameof(data.LocationCode));
            if (await IsCodeDuplicatedAsync(code, excludeId))
                throw new BusinessException("Mã vị trí đã tồn tại trong hệ thống.", nameof(data.LocationCode));

            var name = data.LocationName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên vị trí.", nameof(data.LocationName));
            if (name.Length > MaxLocationNameLength)
                throw new BusinessException($"Tên vị trí tối đa {MaxLocationNameLength} ký tự.", nameof(data.LocationName));

            if (data.Floor?.Trim().Length > MaxFloorLength)
                throw new BusinessException($"Tầng tối đa {MaxFloorLength} ký tự.", nameof(data.Floor));
            if (data.Room?.Trim().Length > MaxRoomLength)
                throw new BusinessException($"Phòng tối đa {MaxRoomLength} ký tự.", nameof(data.Room));
            if (data.Shelf?.Trim().Length > MaxShelfLength)
                throw new BusinessException($"Kệ tối đa {MaxShelfLength} ký tự.", nameof(data.Shelf));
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

        private async Task<bool> IsCodeDuplicatedAsync(string locationCode, int excludeId)
        {
            var code = locationCode.Trim();
            var list = await _locationRepository.ListAsync();

            return list.Any(l =>
                l.LocationId != excludeId &&
                string.Equals(l.LocationCode?.Trim(), code, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
