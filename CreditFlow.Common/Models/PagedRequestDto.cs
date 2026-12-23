namespace CreditFlow.Common.Models
{
    public class PagedRequestDto
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }

        public void Normalize()
        {
            PageNumber = PageNumber < 1 ? 1 : PageNumber;
            PageSize = PageSize is < 1 or > 100 ? 20 : PageSize;
        }
    }
}
