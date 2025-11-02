namespace API.Models;

using System;
using System.ComponentModel.DataAnnotations;
public class EventCreateDto
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [StringLength(256, ErrorMessage = "Email must be at most 256 characters.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(256, ErrorMessage = "Password must be at most 256 characters.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 256 characters.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Venue name is required.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "Venue name must be between 2 and 256 characters.")]
    public string VenueName { get; set; } = null!;

    [Required(ErrorMessage = "Start date is required.")]
    public DateTime StartAt { get; set; }

    [Required(ErrorMessage = "End date is required.")]
    [DateGreaterThan("StartAt", ErrorMessage = "End date must be after start date.")]
    public DateTime EndAt { get; set; }

    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    public double CenterLat { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    public double CenterLng { get; set; }

    [Range(1, 10000, ErrorMessage = "Radius must be between 1 and 10,000 meters.")]
    public double RadiusMeters { get; set; }
}

public class DateGreaterThanAttribute : ValidationAttribute
{
    private readonly string _comparisonProperty;

    public DateGreaterThanAttribute(string comparisonProperty)
    {
        _comparisonProperty = comparisonProperty;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var currentValue = (DateTime?)value;
        var property = validationContext.ObjectType.GetProperty(_comparisonProperty);
        if (property == null)
            return new ValidationResult($"Property {_comparisonProperty} not found.");

        var comparisonValue = (DateTime?)property.GetValue(validationContext.ObjectInstance);

        if (currentValue != null && comparisonValue != null && currentValue <= comparisonValue)
            return new ValidationResult(ErrorMessage ?? "End date must be after start date.");

        return ValidationResult.Success;
    }
}

