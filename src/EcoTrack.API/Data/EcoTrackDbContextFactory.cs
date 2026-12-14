using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EcoTrack.API.Data;

/// <summary>
/// Fábrica de design-time para comandos dotnet-ef (migrations/update) utilizando variáveis de ambiente.
/// </summary>
public class EcoTrackDbContextFactory : IDesignTimeDbContextFactory<EcoTrackDbContext>
{
    public EcoTrackDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var host = Environment.GetEnvironmentVariable("SQLSERVER_HOST") ?? "127.0.0.1";
            var port = Environment.GetEnvironmentVariable("SQLSERVER_PORT") ?? "14333";
            var db = Environment.GetEnvironmentVariable("SQLSERVER_DB") ?? "EcoTrackDB";
            var user = Environment.GetEnvironmentVariable("SQLSERVER_USER") ?? "sa";
            var password = Environment.GetEnvironmentVariable("SQLSERVER_SA_PASSWORD");

            if (!string.IsNullOrWhiteSpace(password))
            {
                connectionString = $"Server={host},{port};Database={db};User Id={user};Password={password};TrustServerCertificate=True;Encrypt=True;";
            }
            else
            {
                // Fallback seguro apenas para geração offline de migrations (sem credencial real)
                connectionString = "Server=127.0.0.1,14333;Database=EcoTrackDB;User Id=sa;Password=CHANGE_ME_LOCAL_ONLY;TrustServerCertificate=True;Encrypt=True;";
            }
        }

        var optionsBuilder = new DbContextOptionsBuilder<EcoTrackDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new EcoTrackDbContext(optionsBuilder.Options);
    }
}
