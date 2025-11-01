namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandRatingDto
{
    [Required(ErrorMessage = "A pontuação é obrigatória.")]
    [Range(1, 5, ErrorMessage = "A pontuação deve estar entre 1 e 5.")]
    public int Score { get; set; }

    [StringLength(1000, MinimumLength = 2, ErrorMessage = "O comentário deve ter entre 2 e 1000 caracteres.")]
    public string? Body { get; set; } = null!;

}