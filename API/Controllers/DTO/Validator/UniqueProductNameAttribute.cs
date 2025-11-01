using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using API.Data; 
namespace API.Models;

public class UniqueProductNameAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var dbContext = validationContext.GetService<AppDbContext>();
        var name = value as string;

        if (name != null && dbContext != null)
        {
            bool exists = dbContext.Products.Any(p => p.Name == name);
            if (exists)
                return new ValidationResult("O nome do produto já está em uso.");
        }

        return ValidationResult.Success;
    }
}
