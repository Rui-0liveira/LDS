namespace API.Models;

public class ValidatePickupDto
{
    public Guid OrderId { get; set; }
    public int PickupCode { get; set; }
}
