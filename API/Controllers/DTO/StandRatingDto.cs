namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for rating a stand.
/// </summary>
public class StandRatingDto
{
    /// <summary>
    /// The score given to the stand.
    /// </summary>
    [Required(ErrorMessage = "Score is required.")]
    [Range(1, 5, ErrorMessage = "Score must be between 1 and 5.")]
    public int Score { get; set; }

    /// <summary>
    /// The comment or review for the stand.
    /// </summary>
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 1000 characters.")]
    public string? Body { get; set; } = null!;

}