namespace SLib23T1080015.BusinessLayer.Common;

public class BusinessException : Exception
{
    public string Field { get; }

    public BusinessException(string message, string field = "") : base(message)
    {
        Field = field;
    }
}
