namespace API.Models;

public class TicketCretateDto
{
    public Guid? Id { get; set; }
    public string OpenMessage { get; set; } = null!;
    public TicketTypeEnum TicketType { get; set; }
    public Guid? CreatedById { get; set; }
    public Guid? ClosedById { get; set; }
}

