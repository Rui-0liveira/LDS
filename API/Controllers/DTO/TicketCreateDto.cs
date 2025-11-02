namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class TicketCreateDto
{
    [Required(ErrorMessage = "Open message is required.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Open message must be between 2 and 1000 characters.")]
    public string OpenMessage { get; set; } = null!;

    [Required(ErrorMessage = "Ticket type is required.")]
    [EnumDataType(typeof(TicketTypeEnum), ErrorMessage = "Invalid ticket type.")]
    public TicketTypeEnum TicketType { get; set; }

    public Guid? ClosedById { get; set; }
}

