namespace API.Models;

/// <summary>
/// Pay request model
/// </summary>
public class PayRequest
{
    /// <summary>
    /// Total amount in the same units as Order.TotalAmount (float, e.g. 12.50)
    /// </summary>
    public float TotalAmount { get; set; }
}
