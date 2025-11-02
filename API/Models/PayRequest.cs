namespace API.Models;

public class PayRequest
{
    // Total amount in the same units as Order.TotalAmount (float, e.g. 12.50)
    public float TotalAmount { get; set; }
}
