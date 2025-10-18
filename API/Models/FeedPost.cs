namespace API.Models;

public class FeedPost
{
    public Guid Id { get; set; }
    public string Text { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    public Guid StandId { get; set; }
    public Stand Stand { get; set; } = null!;
}
