using System;

namespace SLib23T1080015.Models.Entities;

/// <summary>
/// Đợt nhập bản sao của một đầu sách.
/// </summary>
public class AcquisitionBatch
{
    public int BatchId { get; set; }
    public int BookId { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public DateTime AcquisitionDate { get; set; }
    public decimal? UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? SupplierName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}
