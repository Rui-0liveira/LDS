namespace API.Models;

public enum TicketStatusEnum { OPEN, CLOSED }
public enum TicketTypeEnum { EVENT, APP }

public class Ticket
{
    public Guid Id { get; set; }
    public TicketStatusEnum Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string OpenMessage { get; set; } = null!;
    public string? CloseMessage { get; set; }
    public TicketTypeEnum TicketType { get; set; }

    public Guid? CreatedById { get; set; }   
    public Client? CreatedBy { get; set; }
    public Guid? ClosedById { get; set; }    
    public Admin? ClosedBy { get; set; }
}
