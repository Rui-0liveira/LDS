namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class CreateFeedPostDto
{
    [Required(ErrorMessage = "O texto é obrigatório.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "O texto deve ter entre 2 e 1000 caracteres.")]
    public string Text { get; set; } = null!;

}