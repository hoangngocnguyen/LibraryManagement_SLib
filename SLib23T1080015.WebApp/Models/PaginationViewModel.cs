namespace SLib23T1080015.WebApp.Models;

public class PaginationViewModel
{
    public int ItemCount { get; set; }
    public int TotalCount { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public string ItemLabel { get; set; } = "mục";
    public string Action { get; set; } = "Index";
    public string PageIndexParameter { get; set; } = "PageIndex";
    public string PageSizeParameter { get; set; } = "PageSize";
    public string PageSizeInputId { get; set; } = "paginationPageSize";
    public Dictionary<string, string?> RouteValues { get; set; } = new();
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasPrevious => PageIndex > 1;
    public bool HasNext => PageIndex < TotalPages;
}
