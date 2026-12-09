using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến loại bạn đọc (MemberType).
    /// Kiểm tra dữ liệu loại bạn đọc trước khi ghi vào kho dữ liệu.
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
        public async Task<IList<MemberType>> ListAsync()
        {
            return await _memberTypeRepository.ListAsync();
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
        /// Lấy thông tin một loại bạn đọc, ném BusinessException nếu không tìm thấy.
        /// </summary>
        public async Task<MemberType> GetRequiredAsync(int memberTypeId)
        {
            if (memberTypeId <= 0)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

            var memberType = await _memberTypeRepository.GetAsync(memberTypeId);
            if (memberType == null)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

            return memberType;
        }

        /// <summary>
        /// Bổ sung loại bạn đọc mới. Trả về mã loại bạn đọc vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(MemberType data)
        {
            if (data.RenewalDays <= 0) data.RenewalDays = data.LoanPeriodDays;
            await ValidateAsync(data, excludeId: 0);

            data.TypeName = data.TypeName.Trim();
            data.IsActive = true;
            return await _memberTypeRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin loại bạn đọc.
        /// </summary>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.MemberTypeId <= 0)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

            var existing = await _memberTypeRepository.GetAsync(data.MemberTypeId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

            await ValidateAsync(data, excludeId: data.MemberTypeId);

            existing.TypeName = data.TypeName.Trim();
            existing.MaxActiveLoans = data.MaxActiveLoans;
            existing.LoanPeriodDays = data.LoanPeriodDays;
            existing.MaxRenewals = data.MaxRenewals;
            existing.RenewalDays = data.RenewalDays;
            existing.AllowDuplicateBook = data.AllowDuplicateBook;
            existing.IsActive = data.IsActive;
            return await _memberTypeRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa loại bạn đọc. Không cho xóa nếu loại bạn đọc đang được sử dụng (đã gắn với bạn đọc).
        /// </summary>
        public async Task<bool> DeleteAsync(int memberTypeId)
        {
            if (memberTypeId <= 0)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

            var existing = await _memberTypeRepository.GetAsync(memberTypeId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy loại bạn đọc.");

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
        /// Kiểm tra dữ liệu loại bạn đọc theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(MemberType data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var name = data.TypeName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên loại bạn đọc.", nameof(data.TypeName));
            if (name.Length > MaxTypeNameLength)
                throw new BusinessException($"Tên loại bạn đọc tối đa {MaxTypeNameLength} ký tự.", nameof(data.TypeName));
            if (await IsTypeNameDuplicatedAsync(name, excludeId))
                throw new BusinessException("Tên loại bạn đọc đã tồn tại trong hệ thống.", nameof(data.TypeName));

            if (data.MaxActiveLoans < 0)
                throw new BusinessException("Số sách mượn tối đa không được âm.", nameof(data.MaxActiveLoans));
            if (data.LoanPeriodDays <= 0)
                throw new BusinessException("Thời hạn mượn (ngày) phải lớn hơn 0.", nameof(data.LoanPeriodDays));
            if (data.MaxRenewals < 0)
                throw new BusinessException("Số lần gia hạn tối đa không được âm.", nameof(data.MaxRenewals));
            if (data.RenewalDays < 1 || data.RenewalDays > 365)
                throw new BusinessException("Thời gian gia hạn phải từ 1 đến 365 ngày.", nameof(data.RenewalDays));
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
