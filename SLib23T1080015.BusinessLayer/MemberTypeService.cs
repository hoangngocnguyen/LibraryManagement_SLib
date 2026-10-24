using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến loại bạn đọc (MemberType).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
    /// </summary>
    public class MemberTypeService
    {
        private const int MaxTypeNameLength = 255;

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
        /// Lấy thông tin một loại bạn đọc. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<MemberType?> GetAsync(int memberTypeId)
        {
            ValidateId(memberTypeId);
            return await _memberTypeRepository.GetAsync(memberTypeId);
        }

        /// <summary>
        /// Bổ sung loại bạn đọc mới. Trả về mã loại bạn đọc vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(MemberType data)
        {
            Validate(data);
            await EnsureTypeNameNotDuplicatedAsync(data.TypeName, excludeId: 0);

            data.TypeName = data.TypeName.Trim();
            return await _memberTypeRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin loại bạn đọc.
        /// </summary>
        public async Task<bool> UpdateAsync(MemberType data)
        {
            Validate(data);
            ValidateId(data.MemberTypeId);

            var existing = await _memberTypeRepository.GetAsync(data.MemberTypeId);
            if (existing == null)
                throw new InvalidOperationException("Loại bạn đọc không tồn tại");

            await EnsureTypeNameNotDuplicatedAsync(data.TypeName, excludeId: data.MemberTypeId);

            data.TypeName = data.TypeName.Trim();
            return await _memberTypeRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa loại bạn đọc. Không cho xóa nếu loại bạn đọc đang được sử dụng (đã gắn với bạn đọc).
        /// </summary>
        public async Task<bool> DeleteAsync(int memberTypeId)
        {
            ValidateId(memberTypeId);

            var existing = await _memberTypeRepository.GetAsync(memberTypeId);
            if (existing == null)
                throw new InvalidOperationException("Loại bạn đọc không tồn tại");

            if (await _memberTypeRepository.InUseAsync(memberTypeId))
                throw new InvalidOperationException("Loại bạn đọc đang được sử dụng, không thể xóa");

            return await _memberTypeRepository.DeleteAsync(memberTypeId);
        }

        /// <summary>
        /// Kiểm tra loại bạn đọc có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int memberTypeId)
        {
            ValidateId(memberTypeId);
            return await _memberTypeRepository.InUseAsync(memberTypeId);
        }

        #region Private helpers

        private static void ValidateId(int memberTypeId)
        {
            if (memberTypeId <= 0)
                throw new ArgumentException("Mã loại bạn đọc không hợp lệ", nameof(memberTypeId));
        }

        private static void Validate(MemberType data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu loại bạn đọc không được để trống");

            if (string.IsNullOrWhiteSpace(data.TypeName))
                throw new ArgumentException("Tên loại bạn đọc không được để trống", nameof(data));

            if (data.TypeName.Trim().Length > MaxTypeNameLength)
                throw new ArgumentException(
                    $"Tên loại bạn đọc không được vượt quá {MaxTypeNameLength} ký tự", nameof(data));

            if (data.MaxActiveLoans < 0)
                throw new ArgumentException("Số sách mượn tối đa không được âm", nameof(data));

            if (data.LoanPeriodDays <= 0)
                throw new ArgumentException("Thời hạn mượn (ngày) phải lớn hơn 0", nameof(data));

            if (data.MaxRenewals < 0)
                throw new ArgumentException("Số lần gia hạn tối đa không được âm", nameof(data));
        }

        private async Task EnsureTypeNameNotDuplicatedAsync(string typeName, int excludeId)
        {
            var name = typeName.Trim();
            var list = await _memberTypeRepository.ListAsync();

            bool duplicated = list.Any(m =>
                m.MemberTypeId != excludeId &&
                string.Equals(m.TypeName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Tên loại bạn đọc đã tồn tại");
        }

        #endregion
    }
}

