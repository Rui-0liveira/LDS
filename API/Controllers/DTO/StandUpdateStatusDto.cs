namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandUpdateStatusDto
{
    [Required(ErrorMessage = "O status é obrigatório.")]
    [EnumDataType(typeof(StandStatusEnum), ErrorMessage = "Status de stand inválido.")]
    public StandStatusEnum Status { get; set; }
}