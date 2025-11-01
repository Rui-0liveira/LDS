namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class TicketCloseDto
{
    [Required(ErrorMessage = "A mensagem de fechamento é obrigatória.")]
    public string CloseMessage { get; set; } = null!;
}
