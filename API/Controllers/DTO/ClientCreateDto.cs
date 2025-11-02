namespace API.Models;

using System.ComponentModel.DataAnnotations;


public class ClientCreateDto
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, ErrorMessage = "Email must be at most 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, ErrorMessage = "Password must be at most 256 characters.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Age is required.")]
    [Range(12, 100, ErrorMessage = "Age must be between 12 and 100.")]
    public int Age { get; set; }  
}