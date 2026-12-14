using System.ComponentModel.DataAnnotations;

namespace EcoTrack.API.ViewModels;

public class LoginRequestViewModel
{
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "O e-mail informado não possui formato válido.")]
    [StringLength(200, ErrorMessage = "O e-mail deve ter no máximo 200 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [StringLength(128, MinimumLength = 1, ErrorMessage = "A senha deve ter entre 1 e 128 caracteres.")]
    public string Senha { get; set; } = string.Empty;
}

public class UsuarioAutenticadoViewModel
{
    public int Id { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PerfilAcesso { get; init; } = string.Empty;
}

public class LoginResponseViewModel
{
    public string AccessToken { get; init; } = string.Empty;
    public string TokenType { get; init; } = "Bearer";
    public int ExpiresIn { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public UsuarioAutenticadoViewModel Usuario { get; init; } = null!;
}
