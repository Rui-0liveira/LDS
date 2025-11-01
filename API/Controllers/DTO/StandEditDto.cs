namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandEditDto
{
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 256 caracteres.")]
    public string? Name { get; set; }

    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O email deve ter entre 2 e 256 caracteres.")]
    [UniqueEmail]
    public string? Email { get; set; }

    [StringLength(256, MinimumLength = 6, ErrorMessage = "A password deve ter entre 6 e 256 caracteres.")]
    public string? Password { get; set; }

    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Tipo de stand inválido.")]
    public StandTypeEnum? Type { get; set; }
}
