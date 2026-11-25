namespace SLib23T1080015.Models.Entities;

public class Role
{
    public int RoleId { get; set; }
    /// <summary>Tên role, giá trị chuẩn trong CSDL: 'ADMIN', 'EMPLOYEE'</summary>
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
