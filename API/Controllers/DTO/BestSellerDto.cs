namespace API.Models;

public class BestSellerDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int QuantitySold { get; set; }
    public double Revenue { get; set; }    
}