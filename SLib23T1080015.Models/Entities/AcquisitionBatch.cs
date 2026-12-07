using System;

namespace SLib23T1080015.Models.Entities;

/// <summary>
/// Phiếu nhập nhiều đầu sách.
/// </summary>
public class AcquisitionBatch
{
    public int BatchId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public DateTime AcquisitionDate { get; set; }
    public string? SupplierName { get; set; }
    public string? Notes { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime CreatedAt { get; set; }
}
