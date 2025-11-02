namespace API.Models;
using System.ComponentModel.DataAnnotations;


public class StandCreateDto
{
    [Required(ErrorMessage = "Type is required.")]
    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Invalid stand type.")]
    public StandTypeEnum Type { get; set; }

    [Required(ErrorMessage = "Location (latitude) is required.")]
    public double Location_Lat { get; set; }

    [Required(ErrorMessage = "Location (longitude) is required.")]
    public double Location_Lng { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Email must be between 2 and 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string Password { get; set; } = null!;
}
