namespace API.Models;
using System.ComponentModel.DataAnnotations;


public class StandCreateDto
{
    [Required(ErrorMessage = "O tipo de stand é obrigatório.")]
    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Tipo de stand inválido.")]
    public StandTypeEnum Type { get; set; }

    [Required(ErrorMessage = "A localização (latitude) é obrigatória.")]
    public double Location_Lat { get; set; }
   
    [Required(ErrorMessage = "A localização (longitude) é obrigatória.")]
    public double Location_Lng { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 256 caracteres.")]
    public string Name { get; set; } = null!;
    
    [Required(ErrorMessage = "O email é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O email deve ter entre 2 e 256 caracteres.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "A password é obrigatória.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "A password deve ter entre 6 e 256 caracteres.")]
    public string Password { get; set; } = null!;
}
