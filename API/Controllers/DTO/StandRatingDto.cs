namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandRatingDto
{
    [Required(ErrorMessage = "Score is required.")]
    [Range(1, 5, ErrorMessage = "Score must be between 1 and 5.")]
    public int Score { get; set; }

    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Comment must be between 2 and 1000 characters.")]
    public string? Body { get; set; } = null!;

}