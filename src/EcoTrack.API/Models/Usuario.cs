namespace EcoTrack.API.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmailNormalizado { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public PerfilUsuario PerfilAcesso { get; set; } = PerfilUsuario.Operador;
    public bool Ativo { get; set; } = true;
}
