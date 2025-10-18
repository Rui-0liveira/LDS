namespace API.Models;

public enum PaymentStatusEnum { SUCCESSFUL, PENDING, FAILED, CANCELED }

public class Payment
{
    public Guid Id { get; set; }

    public float Amount { get; set; }
    public PaymentStatusEnum Status { get; set; }
    public string? StripePaymentIntentId { get; set; } = null!;
    public string? StripeChargeId { get; set; } = null!;

    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
}
