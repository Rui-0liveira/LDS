namespace API.Models;

/// <summary>
/// Ticket status and type enumerations
/// </summary>
public enum TicketStatusEnum { OPEN, CLOSED }

/// <summary>
/// Ticket type enumeration
/// </summary>
public enum TicketTypeEnum { EVENT, APP }

/// <summary>
/// Ticket model
/// </summary>
public class Ticket
{
    /// <summary>
    /// Ticket identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Ticket status
    /// </summary>
    public TicketStatusEnum Status { get; set; }

    /// <summary>
    /// Ticket creation date and time
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Ticket closing date and time
    /// </summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>
    /// Ticket open message
    /// </summary>
    public string OpenMessage { get; set; } = null!;

    /// <summary>
    /// Ticket close message
    /// </summary>
    public string? CloseMessage { get; set; }

    /// <summary>
    /// Ticket type
    /// </summary>
    public TicketTypeEnum TicketType { get; set; }

    /// <summary>
    /// Identifier of the Client who created the ticket
    /// </summary>
    public Guid? CreatedById { get; set; }

    /// <summary>
    /// Client who created the ticket
    /// </summary>
    public Client? CreatedBy { get; set; }

    /// <summary>
    /// Identifier of the Admin who closed the ticket
    /// </summary>
    public Guid? ClosedById { get; set; }

    /// <summary>
    /// Admin who closed the ticket
    /// </summary>
    public Admin? ClosedBy { get; set; }
}
