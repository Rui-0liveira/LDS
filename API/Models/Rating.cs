namespace API.Models;

public class Rating
{
    public int Score { get; set; }
    public string? Body { get; set; } = null!;

    public Guid UserId { get; set; }   
    public Client User { get; set; } = null!;

    public Guid StandId { get; set; }
    public Stand Stand { get; set; } = null!;
}
