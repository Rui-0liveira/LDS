namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class TicketCreateDto
{
    [Required(ErrorMessage = "A mensagem de abertura é obrigatória.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "A mensagem de abertura deve ter entre 2 e 1000 caracteres.")]
    public string OpenMessage { get; set; } = null!;

    [Required(ErrorMessage = "O tipo de ticket é obrigatório.")]
    [EnumDataType(typeof(TicketTypeEnum), ErrorMessage = "Tipo de ticket inválido.")]
    public TicketTypeEnum TicketType { get; set; }

    public Guid? ClosedById { get; set; }
}

