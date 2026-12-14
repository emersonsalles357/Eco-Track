using System.Text;
using Microsoft.Extensions.Options;

namespace EcoTrack.API.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SigningKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "EcoTrack.API";
    public string Audience { get; set; } = "EcoTrack.Client";
    public int ExpirationMinutes { get; set; } = 30;
    public int ClockSkewSeconds { get; set; } = 30;
}

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    private static readonly string[] PlaceholdersConhecidos =
    {
        "troque",
        "changeme",
        "placeholder",
        "your-secret",
        "sua-chave",
        "example",
        "default",
        "secret-key",
        "jwt_signing_key",
        "substitua",
        "alterar"
    };

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var erros = new List<string>();

        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            erros.Add("Jwt:SigningKey não foi configurada. Defina uma chave aleatória via variável de ambiente 'Jwt__SigningKey'.");
        }
        else
        {
            var key = options.SigningKey.Trim();
            var keyByteCount = Encoding.UTF8.GetByteCount(key);
            if (keyByteCount < 32)
            {
                erros.Add("Jwt:SigningKey deve possuir pelo menos 32 bytes (256 bits) para assinatura HS256.");
            }

            if (EhPlaceholderOuFraca(key))
            {
                erros.Add("Jwt:SigningKey aparenta ser um placeholder ou valor de baixa entropia. Gere uma chave aleatória segura.");
            }
        }

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            erros.Add("Jwt:Issuer deve ser informado.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            erros.Add("Jwt:Audience deve ser informado.");
        }

        if (options.ExpirationMinutes < 5 || options.ExpirationMinutes > 120)
        {
            erros.Add("Jwt:ExpirationMinutes deve estar entre 5 e 120 minutos.");
        }

        if (options.ClockSkewSeconds < 0 || options.ClockSkewSeconds > 120)
        {
            erros.Add("Jwt:ClockSkewSeconds deve estar entre 0 e 120 segundos.");
        }

        return erros.Count > 0
            ? ValidateOptionsResult.Fail(erros)
            : ValidateOptionsResult.Success;
    }

    public static bool EhPlaceholderOuFraca(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }

        var normalizado = valor.Trim().ToLowerInvariant();
        if (PlaceholdersConhecidos.Any(p => normalizado.Contains(p, StringComparison.Ordinal)))
        {
            return true;
        }

        // Rejeita chaves triviais com pouquíssimos caracteres distintos (ex.: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")
        var distintos = normalizado.Distinct().Count();
        return distintos < 8;
    }
}
