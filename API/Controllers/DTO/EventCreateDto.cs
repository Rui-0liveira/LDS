namespace API.Models;

using System;
using System.ComponentModel.DataAnnotations;
public class EventCreateDto
{
    [Required(ErrorMessage = "O email é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [StringLength(256, ErrorMessage = "O email deve ter no máximo 256 caracteres.")]
    [UniqueEmail]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "A password é obrigatória.")]
    [StringLength(256, ErrorMessage = "A password deve ter no máximo 256 caracteres.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 256 caracteres.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "O nome do local é obrigatório.")]
    [StringLength(256, MinimumLength = 2, ErrorMessage = "O nome do local deve ter entre 2 e 256 caracteres.")]
    public string VenueName { get; set; } = null!;

    [Required(ErrorMessage = "A data de início é obrigatória.")]
    public DateTime StartAt { get; set; }

    [Required(ErrorMessage = "A data de fim é obrigatória.")]
    [DateGreaterThan("StartAt", ErrorMessage = "A data de fim deve ser posterior à data de início.")]
    public DateTime EndAt { get; set; }

    [Range(-90, 90, ErrorMessage = "A latitude deve estar entre -90 e 90.")]
    public double CenterLat { get; set; }

    [Range(-180, 180, ErrorMessage = "A longitude deve estar entre -180 e 180.")]
    public double CenterLng { get; set; }

    [Range(1, 10000, ErrorMessage = "O raio deve estar entre 1 e 10.000 metros.")]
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
            return new ValidationResult($"Propriedade {_comparisonProperty} não encontrada.");

        var comparisonValue = (DateTime?)property.GetValue(validationContext.ObjectInstance);

        if (currentValue != null && comparisonValue != null && currentValue <= comparisonValue)
            return new ValidationResult(ErrorMessage ?? "A data final deve ser posterior à data inicial.");

        return ValidationResult.Success;
    }
}

