namespace SLib23T1080015.Models.Entities;

public class EmployeeRole
{
    public int EmployeeId { get; set; }
    public int RoleId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.Now;
}
