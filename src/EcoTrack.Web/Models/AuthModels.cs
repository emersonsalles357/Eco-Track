using System.ComponentModel.DataAnnotations;

namespace EcoTrack.Web.Models;

public sealed class LoginRequestModel
{
    [Required(ErrorMessage = "Informe seu e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um endereço de e-mail válido.")]
    [StringLength(200, ErrorMessage = "O e-mail deve ter no máximo 200 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe sua senha.")]
    [StringLength(128, MinimumLength = 1, ErrorMessage = "A senha deve ter entre 1 e 128 caracteres.")]
    public string Senha { get; set; } = string.Empty;
}

public sealed class AuthenticatedUserModel
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PerfilAcesso { get; set; } = string.Empty;
}

public sealed class LoginResponseModel
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public AuthenticatedUserModel Usuario { get; set; } = new();
}

public sealed class UserSession
{
    public string AccessToken { get; init; } = string.Empty;
    public DateTime ExpiresAtUtc { get; init; }
    public AuthenticatedUserModel Usuario { get; init; } = new();

    public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc.AddSeconds(-5);
    public bool IsAdmin => string.Equals(Usuario.PerfilAcesso, "Admin", StringComparison.OrdinalIgnoreCase);
}
