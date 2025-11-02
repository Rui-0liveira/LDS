namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class AdminCreateDto
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 256 characters.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 1, ErrorMessage = "Email must be between 1 and 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Role is required.")]
    [RegularExpression("^(APP|EVENT)$", ErrorMessage = "Role must be 'APP' or 'EVENT'.")]
    public string Role { get; set; } = null!;
}