namespace API.Models;

/// <summary>
/// FeedPost model
/// </summary>
public class FeedPost
{
    /// <summary>
    /// FeedPost identifier
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// FeedPost text content
    /// </summary>
    public string Text { get; set; } = null!;

    /// <summary>
    /// FeedPost creation date and time
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Associated Stand identifier
    /// </summary>
    public Guid StandId { get; set; }

    /// <summary>
    /// Associated Stand
    /// </summary>
    public Stand Stand { get; set; } = null!;
}
