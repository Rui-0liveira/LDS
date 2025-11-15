namespace API.Models;
using System.ComponentModel.DataAnnotations;

/// <summary>
/// Data Transfer Object for closing a ticket.
/// </summary>
public class TicketCloseDto
{
    /// <summary>
    /// The message provided when closing the ticket.
    /// </summary>
    [Required(ErrorMessage = "A mensagem de fechamento é obrigatória.")]
    [MaxLength(1000, ErrorMessage = "A mensagem de fechamento deve ter no máximo 1000 caracteres.")]
    public string CloseMessage { get; set; } = null!;
}
