namespace API.Models;

/// <summary>
/// Payment status enumeration
/// </summary>
public enum PaymentStatusEnum { SUCCESSFUL, PENDING, FAILED, CANCELED }

/// <summary>
/// Payment model
/// </summary>
public class Payment
{
    /// <summary>
    /// Payment identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Payment amount
    /// </summary>
    public float Amount { get; set; }

    /// <summary>
    /// Payment status
    /// </summary>
    public PaymentStatusEnum Status { get; set; }

    /// <summary>
    /// Stripe Payment Intent ID
    /// </summary>
    public string? StripePaymentIntentId { get; set; } = null!;

    /// <summary>
    /// Stripe Charge ID
    /// </summary>
    public string? StripeChargeId { get; set; } = null!;

    /// <summary>
    /// Associated Order identifier
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Associated Order
    /// </summary>
    public Order Order { get; set; } = null!;
}
