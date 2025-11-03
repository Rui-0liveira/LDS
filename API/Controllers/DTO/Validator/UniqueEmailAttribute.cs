using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using API.Data;
namespace API.Models;

public class UniqueEmailAttribute : ValidationAttribute
{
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
                return new ValidationResult("O email já está em uso.");
        }

        return ValidationResult.Success;
    }
}
