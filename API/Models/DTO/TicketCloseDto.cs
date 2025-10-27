namespace API.Models;

public class TicketCloseDto
{
    public string CloseMessage { get; set; } = null!;
    public TicketStatusEnum Status { get; set; }
    public Guid? ClosedBy{ get; set; }
}
