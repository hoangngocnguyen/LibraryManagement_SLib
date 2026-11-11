namespace SLib23T1080015.BusinessLayer.Common;

/// <summary>
/// Bộ thu gom và kiểm tra lỗi dữ liệu thuần C# (không dùng thư viện ngoài).
/// Hỗ trợ Fluent API để chuỗi kiểm tra ngắn gọn, gom toàn bộ lỗi và ném BusinessException một lần.
/// </summary>
public class ErrorCollector
{
    private readonly List<FieldError> _errors = new();

    /// <summary>Số lượng lỗi đã gom được.</summary>
    public int Count => _errors.Count;

    /// <summary>Có lỗi nào hay không.</summary>
    public bool HasErrors => _errors.Count > 0;

    /// <summary>Danh sách các lỗi hiện tại (chỉ đọc).</summary>
    public IReadOnlyList<FieldError> Errors => _errors;

    /// <summary>Kiểm tra xem một ô nhập đã bị ghi nhận lỗi trước đó hay chưa.</summary>
    public bool HasErrorFor(string field) => _errors.Any(e => e.Field == field);

    /// <summary>
    /// Thêm lỗi trực tiếp vào danh sách.
    /// </summary>
    public ErrorCollector Add(string field, string message)
    {
        _errors.Add(new FieldError(field, message));
        return this;
    }

    /// <summary>
    /// Kiểm tra điều kiện bắt buộc nhập (không được null, rỗng hoặc chỉ có khoảng trắng).
    /// </summary>
    public ErrorCollector Required(string? value, string field, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            _errors.Add(new FieldError(field, $"Vui lòng nhập {label}."));
        }
        return this;
    }

    /// <summary>
    /// Kiểm tra độ dài tối đa của chuỗi. Tự động bỏ qua nếu ô đó đã bị lỗi bắt buộc trước đó.
    /// </summary>
    public ErrorCollector MaxLength(string? value, int max, string field, string label)
    {
        if (!HasErrorFor(field) && value != null && value.Length > max)
        {
            _errors.Add(new FieldError(field, $"{label} không được vượt quá {max} ký tự."));
        }
        return this;
    }

    /// <summary>
    /// Kiểm tra độ dài tối thiểu của chuỗi. Tự động bỏ qua nếu ô đó đã bị lỗi trước đó.
    /// </summary>
    public ErrorCollector MinLength(string? value, int min, string field, string label)
    {
        if (!HasErrorFor(field) && value != null && value.Length < min)
        {
            _errors.Add(new FieldError(field, $"{label} phải có ít nhất {min} ký tự."));
        }
        return this;
    }

    /// <summary>
    /// Kiểm tra giá trị số nguyên trong khoảng cho phép [min, max].
    /// </summary>
    public ErrorCollector Range(int? value, int min, int max, string field, string label)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
        {
            _errors.Add(new FieldError(field, $"{label} phải từ {min} đến {max}."));
        }
        return this;
    }

    /// <summary>
    /// Kiểm tra giá trị số thực / tiền trong khoảng cho phép [min, max].
    /// </summary>
    public ErrorCollector Range(decimal? value, decimal min, decimal max, string field, string label)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
        {
            _errors.Add(new FieldError(field, $"{label} phải từ {min:N0} đến {max:N0}."));
        }
        return this;
    }

    /// <summary>
    /// Kiểm tra một điều kiện logic tùy ý. Nếu isValid = false thì ghi nhận lỗi.
    /// </summary>
    public ErrorCollector Check(bool isValid, string field, string message)
    {
        if (!isValid)
        {
            _errors.Add(new FieldError(field, message));
        }
        return this;
    }

    /// <summary>
    /// Nếu có bất kỳ lỗi nào được ghi nhận, ném ra BusinessException chứa toàn bộ danh sách lỗi.
    /// </summary>
    public void ThrowIfAny()
    {
        if (_errors.Count > 0)
        {
            throw new BusinessException(_errors);
        }
    }
}
