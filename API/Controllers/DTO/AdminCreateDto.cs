namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class AdminCreateDto
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "O nome deve ter entre 1 e 256 caracteres.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "O email é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "O email deve ter entre 1 e 256 caracteres.")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "A password é obrigatória.")]
    [MinLength(6, ErrorMessage = "A password deve ter pelo menos 6 caracteres.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "A password deve ter entre 6 e 256 caracteres.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "O papel (role) é obrigatório.")]
    [RegularExpression("^(APP|EVENT)$", ErrorMessage = "O papel deve ser 'APP' ou 'EVENT'.")]
    public string Role { get; set; } = null!;
}