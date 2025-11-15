namespace API.Models;

public class StandMetricsDto
{
    public int OrdersCount { get; set; }
    public double TotalRevenue { get; set; }
    public BestSellerDto? BestSeller { get; set; }
}