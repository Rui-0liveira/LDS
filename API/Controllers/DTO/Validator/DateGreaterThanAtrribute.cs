using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using API.Data;
namespace API.Models;

/// <summary>
/// Validation attribute to ensure one date is greater than another.
/// </summary>
public class DateGreaterThanAttribute : ValidationAttribute
{
    private readonly string _comparisonProperty;

    /// <summary>
    /// Initializes a new instance of the <see cref="DateGreaterThanAttribute"/> class.
    /// </summary>
    /// <param name="comparisonProperty"></param>
    public DateGreaterThanAttribute(string comparisonProperty)
    {
        _comparisonProperty = comparisonProperty;
    }

    /// <summary>
    /// Validates that the current date is greater than the comparison date.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="validationContext"></param>
    /// <returns></returns>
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