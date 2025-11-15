namespace API.Models;

/// <summary>
/// Rating model
/// </summary>
public class Rating
{
    /// <summary>
    /// Rating score
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// Rating body
    /// </summary>
    public string? Body { get; set; } = null!;

    /// <summary>
    /// Associated User identifier
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Associated User
    /// </summary>
    public Client User { get; set; } = null!;

    /// <summary>
    /// Associated Stand identifier
    /// </summary>
    public Guid StandId { get; set; }

    /// <summary>
    /// Associated Stand
    /// </summary>
    public Stand Stand { get; set; } = null!;
}
