using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.Entities;

namespace SLib23T1080015.BusinessLayer
{
    /// <summary>
    /// Các chức năng nghiệp vụ liên quan đến thể loại (Category).
    /// Dữ liệu đầu vào không hợp lệ hoặc vi phạm nghiệp vụ sẽ throw Exception.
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
        public async Task<IList<Category>> ListAsync()
        {
            return await _categoryRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin một thể loại. Trả về null nếu không tồn tại.
        /// </summary>
        public async Task<Category?> GetAsync(int categoryId)
        {
            ValidateId(categoryId);
            return await _categoryRepository.GetAsync(categoryId);
        }

        /// <summary>
        /// Bổ sung thể loại mới. Trả về mã thể loại vừa tạo.
        /// </summary>
        public async Task<int> AddAsync(Category data)
        {
            await ValidateAsync(data, isNew: true);
            await EnsureNameNotDuplicatedAsync(data.CategoryName, excludeId: 0);

            data.CategoryName = data.CategoryName.Trim();
            data.Description = data.Description?.Trim();
            return await _categoryRepository.AddAsync(data);
        }

        /// <summary>
        /// Cập nhật thông tin thể loại.
        /// </summary>
        public async Task<bool> UpdateAsync(Category data)
        {
            ValidateId(data.CategoryId);
            await ValidateAsync(data, isNew: false);

            var existing = await _categoryRepository.GetAsync(data.CategoryId);
            if (existing == null)
                throw new InvalidOperationException("Thể loại không tồn tại");

            await EnsureNameNotDuplicatedAsync(data.CategoryName, excludeId: data.CategoryId);

            data.CategoryName = data.CategoryName.Trim();
            data.Description = data.Description?.Trim();
            return await _categoryRepository.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa thể loại. Không cho xóa nếu thể loại đang được sử dụng hoặc có thể loại con.
        /// </summary>
        public async Task<bool> DeleteAsync(int categoryId)
        {
            ValidateId(categoryId);

            var existing = await _categoryRepository.GetAsync(categoryId);
            if (existing == null)
                throw new InvalidOperationException("Thể loại không tồn tại");

            if (await _categoryRepository.InUseAsync(categoryId))
                throw new InvalidOperationException("Thể loại đang được sử dụng hoặc có thể loại con, không thể xóa");

            return await _categoryRepository.DeleteAsync(categoryId);
        }

        /// <summary>
        /// Kiểm tra thể loại có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUseAsync(int categoryId)
        {
            ValidateId(categoryId);
            return await _categoryRepository.InUseAsync(categoryId);
        }

        #region Private helpers

        private static void ValidateId(int categoryId)
        {
            if (categoryId <= 0)
                throw new ArgumentException("Mã thể loại không hợp lệ", nameof(categoryId));
        }

        private async Task ValidateAsync(Category data, bool isNew)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data), "Dữ liệu thể loại không được để trống");

            if (string.IsNullOrWhiteSpace(data.CategoryName))
                throw new ArgumentException("Tên thể loại không được để trống", nameof(data));

            if (data.CategoryName.Trim().Length > MaxCategoryNameLength)
                throw new ArgumentException(
                    $"Tên thể loại không được vượt quá {MaxCategoryNameLength} ký tự", nameof(data));

            if (!isNew && data.ParentCategoryId.HasValue && data.ParentCategoryId.Value == data.CategoryId)
                throw new ArgumentException("Thể loại cha không thể là chính nó", nameof(data));

            if (data.ParentCategoryId.HasValue && data.ParentCategoryId.Value > 0)
            {
                var parent = await _categoryRepository.GetAsync(data.ParentCategoryId.Value);
                if (parent == null)
                    throw new ArgumentException("Thể loại cha không tồn tại", nameof(data));
            }
        }

        private async Task EnsureNameNotDuplicatedAsync(string categoryName, int excludeId)
        {
            var name = categoryName.Trim();
            var categories = await _categoryRepository.ListAsync();

            bool duplicated = categories.Any(c =>
                c.CategoryId != excludeId &&
                string.Equals(c.CategoryName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            if (duplicated)
                throw new InvalidOperationException("Tên thể loại đã tồn tại");
        }

        #endregion
    }
}

