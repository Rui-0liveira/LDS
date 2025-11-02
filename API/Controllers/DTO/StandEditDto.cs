namespace API.Models;
using System.ComponentModel.DataAnnotations;

public class StandEditDto
{
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string? Name { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Email must be between 2 and 256 characters.")]
    [UniqueEmail]
    public string? Email { get; set; }

    [StringLength(256, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 256 characters.")]
    public string? Password { get; set; }

    [EnumDataType(typeof(StandTypeEnum), ErrorMessage = "Invalid stand type.")]
    public StandTypeEnum? Type { get; set; }
}
