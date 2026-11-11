using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến thể loại (Category).
    /// Validate dùng ErrorCollector để gom lỗi và ném BusinessException.
    /// </summary>
    public class CategoryService
    {
        private const int MaxCategoryNameLength = 255;

        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository
                ?? throw new ArgumentNullException(nameof(categoryRepository));
        }

        /// <summary>
        /// Lấy danh sách thể loại.
        /// </summary>
        public Task<IList<Category>> ListAsync()
        {
            return _categoryRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một thể loại. Trả về null nếu không tồn tại hoặc ID không hợp lệ.
        /// </summary>
        public async Task<Category?> GetAsync(int categoryId)
        {
            if (categoryId <= 0) return null;
            return await _categoryRepository.GetAsync(categoryId);
        }

        /// <summary>
        /// Lấy thông tin một thể loại, ném NotFoundException nếu không tìm thấy.
        /// </summary>
        public async Task<Category> GetRequiredAsync(int categoryId)
        {
            if (categoryId <= 0)
                throw new NotFoundException("Mã thể loại không hợp lệ.");

            var category = await _categoryRepository.GetAsync(categoryId);
            if (category == null)
                throw new NotFoundException("Thể loại không tồn tại hoặc đã bị xóa.");

            return category;
        }

        /// <summary>
        /// Bổ sung thể loại mới. Trả về mã thể loại vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Category data)
        {
            await ValidateAsync(data, excludeId: 0);

            data.CategoryName = data.CategoryName.Trim();
            data.Description = data.Description?.Trim();
            return await _categoryRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin thể loại.
        /// </summary>
        public async Task<bool> UpdateAsync(Category data)
        {
            if (data == null || data.CategoryId <= 0)
                throw new NotFoundException("Mã thể loại không hợp lệ.");

            var existing = await _categoryRepository.GetAsync(data.CategoryId);
            if (existing == null)
                throw new NotFoundException("Thể loại không tồn tại hoặc đã bị xóa.");

            await ValidateAsync(data, excludeId: data.CategoryId);

            data.CategoryName = data.CategoryName.Trim();
            data.Description = data.Description?.Trim();
            return await _categoryRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa thể loại. Không cho xóa nếu thể loại đang được sử dụng hoặc có thể loại con.
        /// </summary>
        public async Task<bool> DeleteAsync(int categoryId)
        {
            if (categoryId <= 0)
                throw new NotFoundException("Mã thể loại không hợp lệ.");

            var existing = await _categoryRepository.GetAsync(categoryId);
            if (existing == null)
                throw new NotFoundException("Thể loại không tồn tại hoặc đã bị xóa.");

            if (await _categoryRepository.InUseAsync(categoryId))
                throw new BusinessException("Thể loại đang được sử dụng hoặc có thể loại con, không thể xóa.");

            return await _categoryRepository.DeleteAsync(categoryId);
        }

        /// <summary>
        /// Kiểm tra thể loại có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int categoryId)
        {
            if (categoryId <= 0) return false;
            return await _categoryRepository.InUseAsync(categoryId);
        }

        #region Private helpers

        /// <summary>
        /// Kiểm tra toàn diện dữ liệu và nghiệp vụ của thể loại, gom tất cả ô sai bằng ErrorCollector.
        /// </summary>
        private async Task ValidateAsync(Category data, int excludeId)
        {
            if (data == null)
                throw new BusinessException("Dữ liệu thể loại không được để trống.");

            var errors = new ErrorCollector();

            // 1. Kiểm tra ô Tên thể loại
            errors.Required(data.CategoryName, nameof(data.CategoryName), "tên thể loại")
                  .MaxLength(data.CategoryName?.Trim(), MaxCategoryNameLength, nameof(data.CategoryName), "Tên thể loại");

            // Kiểm tra trùng tên từ CSDL
            if (!string.IsNullOrWhiteSpace(data.CategoryName) && data.CategoryName.Trim().Length <= MaxCategoryNameLength)
            {
                var duplicated = await IsNameDuplicatedAsync(data.CategoryName, excludeId);
                errors.Check(!duplicated, nameof(data.CategoryName), "Tên thể loại đã tồn tại trong hệ thống.");
            }

            // 2. Kiểm tra ô Thể loại cha
            if (excludeId > 0 && data.ParentCategoryId.HasValue)
            {
                errors.Check(data.ParentCategoryId.Value != excludeId, nameof(data.ParentCategoryId), "Thể loại cha không thể là chính nó.");
            }

            if (data.ParentCategoryId.HasValue && data.ParentCategoryId.Value > 0)
            {
                var parent = await _categoryRepository.GetAsync(data.ParentCategoryId.Value);
                errors.Check(parent != null, nameof(data.ParentCategoryId), "Thể loại cha không tồn tại.");
            }

            // Gom tất cả lỗi và ném BusinessException
            errors.ThrowIfAny();
        }

        private async Task<bool> IsNameDuplicatedAsync(string categoryName, int excludeId)
        {
            var name = categoryName.Trim();
            var categories = await _categoryRepository.ListAsync();

            return categories.Any(c =>
                c.CategoryId != excludeId &&
                string.Equals(c.CategoryName?.Trim(), name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
