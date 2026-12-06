namespace SLib23T1080015.Models.Entities;

/// <summary>Một đầu sách cùng số lượng và đơn giá trên phiếu nhập.</summary>
public class AcquisitionBatchItem
{
    public int BatchItemId { get; set; }
    public int BatchId { get; set; }
    public int BookId { get; set; }
    public decimal? UnitPrice { get; set; }
    public int Quantity { get; set; }
}
