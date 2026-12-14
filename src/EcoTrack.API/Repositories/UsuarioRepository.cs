using EcoTrack.API.Data;
using EcoTrack.API.Interfaces;
using EcoTrack.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly EcoTrackDbContext _context;

    public UsuarioRepository(EcoTrackDbContext context)
    {
        _context = context;
    }

    public Task<Usuario?> ObterPorEmailNormalizadoParaAtualizacaoAsync(
        string emailNormalizado,
        CancellationToken cancellationToken)
    {
        return _context.Usuarios
            .FirstOrDefaultAsync(u => u.EmailNormalizado == emailNormalizado, cancellationToken);
    }
}
