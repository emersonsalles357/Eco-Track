using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using EcoTrack.API.Models.Exceptions;
using EcoTrack.API.Security;
using EcoTrack.API.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace EcoTrack.API.Services;

public class AuthService : IAuthService
{
    private const string MensagemCredenciaisInvalidas = "Credenciais inválidas.";

    private readonly EcoTrackDbContext _context;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ILogger<AuthService> _logger;
    private static string? _cachedDummyHash;
    private static readonly object DummyHashLock = new();

    public AuthService(
        EcoTrackDbContext context,
        IUsuarioRepository usuarioRepository,
        IPasswordHasher<Usuario> passwordHasher,
        IJwtTokenService jwtTokenService,
        ICurrentUserAccessor currentUser,
        ILogger<AuthService> logger)
    {
        _context = context;
        _usuarioRepository = usuarioRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
        _logger = logger;
    }

    private string ObterDummyHash()
    {
        if (_cachedDummyHash is not null)
        {
            return _cachedDummyHash;
        }

        lock (DummyHashLock)
        {
            _cachedDummyHash ??= _passwordHasher.HashPassword(new Usuario(), "dummy-timing-guard-placeholder");
            return _cachedDummyHash;
        }
    }

    public async Task<LoginResponseViewModel> AutenticarAsync(
        LoginRequestViewModel request,
        CancellationToken cancellationToken)
    {
        var emailNormalizado = EmailNormalizer.Normalize(request.Email);
        var usuario = await _usuarioRepository.ObterPorEmailNormalizadoParaAtualizacaoAsync(
            emailNormalizado,
            cancellationToken);

        if (usuario is null)
        {
            // Executa verificação simulada para reduzir diferença de tempo entre usuário inexistente e senha incorreta
            _passwordHasher.VerifyHashedPassword(new Usuario(), ObterDummyHash(), request.Senha);
            _logger.LogWarning(
                "Falha de autenticação: motivo={Reason} traceId={TraceId} timestampUtc={TimestampUtc}",
                "UserNotFound",
                _currentUser.TraceId,
                DateTime.UtcNow);
            throw new UnauthorizedDomainException(MensagemCredenciaisInvalidas);
        }

        if (!usuario.Ativo)
        {
            _passwordHasher.VerifyHashedPassword(usuario, ObterDummyHash(), request.Senha);
            _logger.LogWarning(
                "Falha de autenticação: motivo={Reason} usuarioId={UsuarioId} traceId={TraceId} timestampUtc={TimestampUtc}",
                "InactiveUser",
                usuario.Id,
                _currentUser.TraceId,
                DateTime.UtcNow);
            throw new UnauthorizedDomainException(MensagemCredenciaisInvalidas);
        }

        var resultadoHash = _passwordHasher.VerifyHashedPassword(usuario, usuario.SenhaHash, request.Senha);
        if (resultadoHash == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Falha de autenticação: motivo={Reason} usuarioId={UsuarioId} traceId={TraceId} timestampUtc={TimestampUtc}",
                "InvalidPassword",
                usuario.Id,
                _currentUser.TraceId,
                DateTime.UtcNow);
            throw new UnauthorizedDomainException(MensagemCredenciaisInvalidas);
        }

        if (resultadoHash == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = _passwordHasher.HashPassword(usuario, request.Senha);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Hash de senha atualizado automaticamente (rehash): usuarioId={UsuarioId} traceId={TraceId} timestampUtc={TimestampUtc}",
                usuario.Id,
                _currentUser.TraceId,
                DateTime.UtcNow);
        }

        var tokenResult = _jwtTokenService.GenerateToken(usuario);

        _logger.LogInformation(
            "Autenticação concluída com sucesso: usuarioId={UsuarioId} perfil={Perfil} jti={TokenId} expiresAtUtc={ExpiresAtUtc} traceId={TraceId} timestampUtc={TimestampUtc}",
            usuario.Id,
            usuario.PerfilAcesso,
            tokenResult.TokenId,
            tokenResult.ExpiresAtUtc,
            _currentUser.TraceId,
            DateTime.UtcNow);

        return new LoginResponseViewModel
        {
            AccessToken = tokenResult.AccessToken,
            TokenType = "Bearer",
            ExpiresIn = tokenResult.ExpiresInSeconds,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            Usuario = new UsuarioAutenticadoViewModel
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                PerfilAcesso = usuario.PerfilAcesso.ToString()
            }
        };
    }
}
