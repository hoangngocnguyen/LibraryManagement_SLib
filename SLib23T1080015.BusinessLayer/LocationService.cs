using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến vị trí lưu trữ (Location).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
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
        public Task<IList<Location>> ListAsync()
        {
            return _locationRepository.ListAsync();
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
        /// Lấy thông tin một vị trí lưu trữ, ném NotFoundException nếu không tìm thấy.
        /// </summary>
        public async Task<Location> GetRequiredAsync(int locationId)
        {
            if (locationId <= 0)
                throw new NotFoundException("Mã vị trí không hợp lệ.");

            var location = await _locationRepository.GetAsync(locationId);
            if (location == null)
                throw new NotFoundException("Vị trí lưu trữ không tồn tại hoặc đã bị xóa.");

            return location;
        }

        /// <summary>
        /// Bổ sung vị trí lưu trữ mới. Trả về mã vị trí vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Location data)
        {
            await ValidateAsync(data, excludeId: 0);

            TrimData(data);
            return await _locationRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin vị trí lưu trữ.
        /// </summary>
        public async Task<bool> UpdateAsync(Location data)
        {
            if (data == null || data.LocationId <= 0)
                throw new NotFoundException("Mã vị trí không hợp lệ.");

            var existing = await _locationRepository.GetAsync(data.LocationId);
            if (existing == null)
                throw new NotFoundException("Vị trí lưu trữ không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.LocationId);

            TrimData(data);
            return await _locationRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa vị trí lưu trữ. Không cho xóa nếu vị trí đang được sử dụng (đã gắn với bản sao sách).
        /// </summary>
        public async Task<bool> DeleteAsync(int locationId)
        {
            if (locationId <= 0)
                throw new NotFoundException("Mã vị trí không hợp lệ.");

            var existing = await _locationRepository.GetAsync(locationId);
            if (existing == null)
                throw new NotFoundException("Vị trí lưu trữ không tồn tại hoặc đã bị xóa.");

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
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của vị trí lưu trữ, gom tất cả ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(Location data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu vị trí lưu trữ không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Mã vị trí
            errors.Required(data.LocationCode, nameof(data.LocationCode), "mã vị trí")
                  .MaxLength(data.LocationCode?.Trim(), MaxLocationCodeLength, nameof(data.LocationCode), "Mã vị trí");

            if (!string.IsNullOrWhiteSpace(data.LocationCode) && data.LocationCode.Trim().Length <= MaxLocationCodeLength)
            {
                var codeDuplicated = await IsCodeDuplicatedAsync(data.LocationCode, excludeId);
                errors.Check(!codeDuplicated, nameof(data.LocationCode), "Mã vị trí đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra ô Tên vị trí
            errors.Required(data.LocationName, nameof(data.LocationName), "tên vị trí")
                  .MaxLength(data.LocationName?.Trim(), MaxLocationNameLength, nameof(data.LocationName), "Tên vị trí");

            // 3. Kiểm tra độ dài các ô phụ: Tầng, Phòng, Kệ
            errors.MaxLength(data.Floor?.Trim(), MaxFloorLength, nameof(data.Floor), "Tầng")
                  .MaxLength(data.Room?.Trim(), MaxRoomLength, nameof(data.Room), "Phòng")
                  .MaxLength(data.Shelf?.Trim(), MaxShelfLength, nameof(data.Shelf), "Kệ");

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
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
