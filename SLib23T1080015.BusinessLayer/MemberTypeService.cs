using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến loại bạn đọc (MemberType).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
    /// </summary>
    public class MemberTypeService
    {
        private const int MaxTypeNameLength = 100;

        private readonly IMemberTypeRepository _memberTypeRepository;

        public MemberTypeService(IMemberTypeRepository memberTypeRepository)
        {
            _memberTypeRepository = memberTypeRepository
                ?? throw new ArgumentNullException(nameof(memberTypeRepository));
        }

        /// <summary>
        /// Lấy danh sách loại bạn đọc.
        /// </summary>
        public Task<IList<MemberType>> ListAsync()
        {
            return _memberTypeRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một loại bạn đọc. Trả về null nếu không tồn tại hoặc ID không hợp lệ.
        /// </summary>
        public async Task<MemberType?> GetAsync(int memberTypeId)
        {
            if (memberTypeId <= 0) return null;
            return await _memberTypeRepository.GetAsync(memberTypeId);
        }

        /// <summary>
        /// Lấy thông tin một loại bạn đọc, ném NotFoundException nếu không tìm thấy.
        /// </summary>
        public async Task<MemberType> GetRequiredAsync(int memberTypeId)
        {
            if (memberTypeId <= 0)
                throw new NotFoundException("Mã loại bạn đọc không hợp lệ.");

            var memberType = await _memberTypeRepository.GetAsync(memberTypeId);
            if (memberType == null)
                throw new NotFoundException("Loại bạn đọc không tồn tại hoặc đã bị xóa.");

            return memberType;
        }

        /// <summary>
        /// Bổ sung loại bạn đọc mới. Trả về mã loại bạn đọc vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(MemberType data)
        {
            await ValidateAsync(data, excludeId: 0);

            data.TypeName = data.TypeName.Trim();
            return await _memberTypeRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin loại bạn đọc.
        /// </summary>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            if (data == null || data.MemberTypeId <= 0)
                throw new NotFoundException("Mã loại bạn đọc không hợp lệ.");

            var existing = await _memberTypeRepository.GetAsync(data.MemberTypeId);
            if (existing == null)
                throw new NotFoundException("Loại bạn đọc không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.MemberTypeId);

            data.TypeName = data.TypeName.Trim();
            return await _memberTypeRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa loại bạn đọc. Không cho xóa nếu loại bạn đọc đang được sử dụng (đã gắn với bạn đọc).
        /// </summary>
        public async Task<bool> DeleteAsync(int memberTypeId)
        {
            if (memberTypeId <= 0)
                throw new NotFoundException("Mã loại bạn đọc không hợp lệ.");

            var existing = await _memberTypeRepository.GetAsync(memberTypeId);
            if (existing == null)
                throw new NotFoundException("Loại bạn đọc không tồn tại hoặc đã bị xóa.");

            if (await _memberTypeRepository.InUseAsync(memberTypeId))
                throw new BusinessException("Loại bạn đọc đang được sử dụng, không thể xóa.");

            return await _memberTypeRepository.DeleteAsync(memberTypeId);
        }

        /// <summary>
        /// Kiểm tra loại bạn đọc có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int memberTypeId)
        {
            if (memberTypeId <= 0) return false;
            return await _memberTypeRepository.InUseAsync(memberTypeId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của loại bạn đọc, gom tất cả ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(MemberType data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu loại bạn đọc không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Tên loại bạn đọc
            errors.Required(data.TypeName, nameof(data.TypeName), "tên loại bạn đọc")
                  .MaxLength(data.TypeName?.Trim(), MaxTypeNameLength, nameof(data.TypeName), "Tên loại bạn đọc");

            if (!string.IsNullOrWhiteSpace(data.TypeName) && data.TypeName.Trim().Length <= MaxTypeNameLength)
            {
                var duplicated = await IsTypeNameDuplicatedAsync(data.TypeName, excludeId);
                errors.Check(!duplicated, nameof(data.TypeName), "Tên loại bạn đọc đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra các ràng buộc số
            errors.Check(data.MaxActiveLoans >= 0, nameof(data.MaxActiveLoans), "Số sách mượn tối đa không được âm.")
                  .Check(data.LoanPeriodDays > 0, nameof(data.LoanPeriodDays), "Thời hạn mượn (ngày) phải lớn hơn 0.")
                  .Check(data.MaxRenewals >= 0, nameof(data.MaxRenewals), "Số lần gia hạn tối đa không được âm.");

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
        }

        private async Task<bool> IsTypeNameDuplicatedAsync(string typeName, int excludeId)
        {
            var name = typeName.Trim();
            var list = await _memberTypeRepository.ListAsync();

            return list.Any(m =>
                m.MemberTypeId != excludeId &&
                string.Equals(m.TypeName?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
