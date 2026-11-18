using SLib23T1080015.BusinessLayer.Common;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến thể loại (Category).
    /// Kiểm tra dữ liệu thể loại trước khi ghi vào kho dữ liệu.
    /// </summary>
    public class CategoryService
    {
        private const int MaxCategoryNameLength = 150;

        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository
                ?? throw new ArgumentNullException(nameof(categoryRepository));
        }

        /// <summary>
        /// Lấy danh sách thể loại.
        /// </summary>
        public async Task<IList<Category>> ListAsync()
        {
            return await _categoryRepository.ListAsync();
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
        /// Lấy thông tin một thể loại, ném BusinessException nếu không tìm thấy.
        /// </summary>
        public async Task<Category> GetRequiredAsync(int categoryId)
        {
            if (categoryId <= 0)
                throw new BusinessException("Không tìm thấy thể loại.");

            var category = await _categoryRepository.GetAsync(categoryId);
            if (category == null)
                throw new BusinessException("Không tìm thấy thể loại.");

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
            data.IsActive = true;
            return await _categoryRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin thể loại.
        /// </summary>
        public async Task<bool> UpdateAsync(Category data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (data.CategoryId <= 0)
                throw new BusinessException("Không tìm thấy thể loại.");

            var existing = await _categoryRepository.GetAsync(data.CategoryId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy thể loại.");

            await ValidateAsync(data, excludeId: data.CategoryId);

            existing.CategoryName = data.CategoryName.Trim();
            existing.ParentCategoryId = data.ParentCategoryId;
            existing.Description = data.Description?.Trim();
            return await _categoryRepository.UpdateAsync(existing);
        }

        /// <summary>
        /// Xóa thể loại. Không cho xóa nếu thể loại đang được sử dụng hoặc có thể loại con.
        /// </summary>
        public async Task<bool> DeleteAsync(int categoryId)
        {
            if (categoryId <= 0)
                throw new BusinessException("Không tìm thấy thể loại.");

            var existing = await _categoryRepository.GetAsync(categoryId);
            if (existing == null)
                throw new BusinessException("Không tìm thấy thể loại.");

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
        /// Kiểm tra dữ liệu thể loại theo thứ tự ưu tiên.
        /// </summary>
        private async Task ValidateAsync(Category data, int excludeId)
        {
            ArgumentNullException.ThrowIfNull(data);

            var name = data.CategoryName?.Trim();
            if (string.IsNullOrEmpty(name))
                throw new BusinessException("Vui lòng nhập tên thể loại.", nameof(data.CategoryName));
            if (name.Length > MaxCategoryNameLength)
                throw new BusinessException($"Tên thể loại tối đa {MaxCategoryNameLength} ký tự.", nameof(data.CategoryName));
            if (await IsNameDuplicatedAsync(name, excludeId))
                throw new BusinessException("Tên thể loại đã tồn tại trong hệ thống.", nameof(data.CategoryName));

            if (excludeId > 0 && data.ParentCategoryId == excludeId)
                throw new BusinessException("Thể loại cha không thể là chính nó.", nameof(data.ParentCategoryId));
            if (data.ParentCategoryId > 0 && await _categoryRepository.GetAsync(data.ParentCategoryId.Value) == null)
                throw new BusinessException("Thể loại cha không tồn tại.", nameof(data.ParentCategoryId));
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
