using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using API.Data;
namespace API.Models;

/// <summary>
/// Validation attribute to ensure the email is unique across multiple entities.
/// </summary>
public class UniqueEmailAttribute : ValidationAttribute
{
    /// <summary>
    /// Validates that the email is unique across Events, Admins, Clients, and Stands.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="validationContext"></param>
    /// <returns></returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var dbContext = validationContext.GetService<AppDbContext>();
        var email = value as string;

        if (email != null && dbContext != null)
        {
            bool exists = dbContext.Events.Any(e => e.Email == email) ||
            dbContext.Admins.Any(a => a.Email == email) ||
            dbContext.Clients.Any(u => u.Email == email) ||
            dbContext.Stands.Any(o => o.Email == email);
            if (exists)
                return new ValidationResult("Email already in use.");
        }

        return ValidationResult.Success;
    }
}
