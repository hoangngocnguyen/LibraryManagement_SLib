namespace SLib23T1080015.BusinessLayer.Common;

/// <summary>
/// Đại diện cho lỗi của một trường nhập liệu cụ thể.
/// </summary>
/// <param name="Field">Tên thuộc tính/ô nhập liệu (dùng nameof để tránh gõ sai).</param>
/// <param name="Message">Thông báo lỗi hiển thị cho người dùng.</param>
public record FieldError(string Field, string Message);

/// <summary>
/// Ngoại lệ đại diện cho các lỗi vi phạm dữ liệu nhập hoặc quy tắc nghiệp vụ.
/// Được bắt tự động bởi BusinessExceptionFilter ở WebApp để hiển thị cho người dùng.
/// </summary>
public class BusinessException : Exception
{
    public IReadOnlyList<FieldError> Errors { get; }

    /// <summary>
    /// Tạo ngoại lệ cho một lỗi đơn lẻ (có thể gắn với một ô nhập hoặc lỗi chung).
    /// </summary>
    public BusinessException(string message, string? field = null) 
        : base(message)
    {
        Errors = new[] { new FieldError(field ?? string.Empty, message) };
    }

    /// <summary>
    /// Tạo ngoại lệ từ danh sách nhiều lỗi gom được qua ErrorCollector.
    /// </summary>
    public BusinessException(IEnumerable<FieldError> errors)
        : base(FormatMessages(errors))
    {
        Errors = errors is IReadOnlyList<FieldError> readOnly ? readOnly : errors.ToList();
    }

    private static string FormatMessages(IEnumerable<FieldError> errors)
    {
        var list = errors?.Select(e => e.Message).Where(m => !string.IsNullOrWhiteSpace(m)).ToList();
        return list != null && list.Count > 0 ? string.Join("; ", list) : "Dữ liệu không hợp lệ.";
    }
}

/// <summary>
/// Ngoại lệ đặc biệt khi không tìm thấy dữ liệu cần thao tác trong CSDL.
/// Filter sẽ bắt ngoại lệ này để chuyển hướng về trang danh sách kèm thông báo lỗi.
/// </summary>
public class NotFoundException : BusinessException
{
    public NotFoundException(string message = "Không tìm thấy dữ liệu yêu cầu hoặc dữ liệu đã bị xóa.") 
        : base(message, string.Empty) 
    { 
    }
}
