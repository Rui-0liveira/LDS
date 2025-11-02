namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class TicketCloseDto
{
    [Required(ErrorMessage = "A mensagem de fechamento é obrigatória.")]
    [MaxLength(1000, ErrorMessage = "A mensagem de fechamento deve ter no máximo 1000 caracteres.")]
    public string CloseMessage { get; set; } = null!;
}
