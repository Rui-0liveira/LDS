namespace API.Models;

using System.ComponentModel.DataAnnotations;


public class ClientCreateDto
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 256 caracteres.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "O email é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [StringLength(256, ErrorMessage = "O email deve ter no máximo 256 caracteres.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "A password é obrigatória.")]
    [StringLength(256, ErrorMessage = "A password deve ter no máximo 256 caracteres.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "A idade é obrigatória.")]
    [Range(12, 100, ErrorMessage = "A idade deve estar entre 12 e 100 anos.")]
    public int Age { get; set; }  
}