namespace API.Models;

public class EventAdmin
{
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;

    public Guid UserId { get; set; }
    public Admin Admin { get; set; } = null!;
}
