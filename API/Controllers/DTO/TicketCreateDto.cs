namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new ticket.
/// </summary>
public class TicketCreateDto
{
    /// <summary>
    /// The message provided when opening the ticket.
    /// </summary>
    [Required(ErrorMessage = "Open message is required.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Open message must be between 2 and 1000 characters.")]
    public string OpenMessage { get; set; } = null!;

    /// <summary>
    /// The type of the ticket.
    /// </summary>
    [Required(ErrorMessage = "Ticket type is required.")]
    [EnumDataType(typeof(TicketTypeEnum), ErrorMessage = "Invalid ticket type.")]
    public TicketTypeEnum TicketType { get; set; }

    /// <summary>
    /// The ID of the user who closed the ticket (optional, is use here if the account is that closes is Event).
    /// </summary>
    public Guid? ClosedById { get; set; }
}

