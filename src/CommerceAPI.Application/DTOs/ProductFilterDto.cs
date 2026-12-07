namespace CommerceAPI.Application.DTOs;

public class ProductFilterDto
{
    public int? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public string? Search { get; set; }
    
    public string? SortBy { get; set; }

    public string SortDirection { get; set; } = "asc";
    
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } =5;
}