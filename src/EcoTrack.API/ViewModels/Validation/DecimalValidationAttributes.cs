using System.ComponentModel.DataAnnotations;

namespace EcoTrack.API.ViewModels.Validation;

/// <summary>
/// Valida que um valor decimal não possui mais do que a quantidade máxima permitida de casas decimais
/// (compatível com decimal(12,2) no SQL Server e independente da cultura local).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class MaxDecimalPlacesAttribute : ValidationAttribute
{
    public int MaxPlaces { get; }

    public MaxDecimalPlacesAttribute(int maxPlaces)
    {
        MaxPlaces = maxPlaces;
        ErrorMessage = $"O valor informado deve possuir no máximo {maxPlaces} casa(s) decimal(is).";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is decimal decimalValue)
        {
            if (decimal.Round(decimalValue, MaxPlaces, MidpointRounding.AwayFromZero) != decimalValue)
            {
                return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
            }
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Valida intervalo decimal de forma independente da cultura (evita erros em ambientes pt-BR com vírgula decimal).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class DecimalRangeInvariantAttribute : ValidationAttribute
{
    private readonly decimal _min;
    private readonly decimal _max;

    public DecimalRangeInvariantAttribute(double min, double max)
    {
        _min = Convert.ToDecimal(min);
        _max = Convert.ToDecimal(max);
    }

    public DecimalRangeInvariantAttribute(string minInvariant, string maxInvariant)
    {
        _min = decimal.Parse(minInvariant, System.Globalization.CultureInfo.InvariantCulture);
        _max = decimal.Parse(maxInvariant, System.Globalization.CultureInfo.InvariantCulture);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is decimal decimalValue)
        {
            if (decimalValue < _min || decimalValue > _max)
            {
                return new ValidationResult(
                    ErrorMessage ?? $"O valor deve estar entre {_min:F2} e {_max:F2}.");
            }
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Valida que uma string obrigatória não contém apenas espaços e respeita comprimento mínimo/máximo após Trim.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class TrimmedStringLengthAttribute : ValidationAttribute
{
    public int MinimumLength { get; }
    public int MaximumLength { get; }

    public TrimmedStringLengthAttribute(int minimumLength, int maximumLength)
    {
        MinimumLength = minimumLength;
        MaximumLength = maximumLength;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is string text)
        {
            var trimmed = text.Trim();
            if (trimmed.Length < MinimumLength || trimmed.Length > MaximumLength)
            {
                return new ValidationResult(
                    ErrorMessage ?? $"O campo deve conter entre {MinimumLength} e {MaximumLength} caracteres úteis.");
            }
        }

        return ValidationResult.Success;
    }
}
