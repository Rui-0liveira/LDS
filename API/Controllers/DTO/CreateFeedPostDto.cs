namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for creating a new feed post.
/// </summary>
public class CreateFeedPostDto
{
    /// <summary>
    /// The text content of the feed post.
    /// </summary>
    [Required(ErrorMessage = "Text is required.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Text must be between 2 and 1000 characters.")]
    public string Text { get; set; } = null!;

}