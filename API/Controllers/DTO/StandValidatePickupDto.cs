using System.ComponentModel.DataAnnotations;

namespace API.Models;

public class StandValidatePickupDto
{
    [Required]
    public Guid OrderId { get; set; }

    [Required]
    [StringLength(32, MinimumLength = 1)]
    public string PickupCode { get; set; } = null!;
}