using EcoTrack.API.Models;
using EcoTrack.API.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.API.Data;

public static class SeedData
{
    public const string DemoAdminEmail = "admin@ecotrack.example.test";
    public const string DemoOperadorEmail = "operador@ecotrack.example.test";

    public static async Task InitializeAsync(EcoTrackDbContext context, ILogger logger, CancellationToken cancellationToken = default)
    {
        if (await context.TiposResiduo.AnyAsync(cancellationToken) ||
            await context.PontosColeta.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed operacional ignorado: dados de domínio já existem no banco.");
            return;
        }

        var now = DateTime.UtcNow;

        var papel = new TipoResiduo
        {
            Nome = "Papel",
            Categoria = "Seco",
            Reciclavel = true,
            Perigoso = false,
            OrientacaoDescarte = "Manter seco e limpo, sem restos de alimentos ou gordura."
        };
        var plastico = new TipoResiduo
        {
            Nome = "Plástico",
            Categoria = "Seco",
            Reciclavel = true,
            Perigoso = false,
            OrientacaoDescarte = "Esvaziar e higienizar embalagens antes do descarte."
        };
        var vidro = new TipoResiduo
        {
            Nome = "Vidro",
            Categoria = "Seco",
            Reciclavel = true,
            Perigoso = false,
            OrientacaoDescarte = "Descartar embalagens inteiras ou devidamente protegidas se quebradas."
        };
        var metal = new TipoResiduo
        {
            Nome = "Metal",
            Categoria = "Seco",
            Reciclavel = true,
            Perigoso = false,
            OrientacaoDescarte = "Higienizar latas e tampas metálicas; amassar para otimizar volume."
        };
        var organico = new TipoResiduo
        {
            Nome = "Orgânico",
            Categoria = "Úmido",
            Reciclavel = false,
            Perigoso = false,
            OrientacaoDescarte = "Encaminhar para compostagem quando possível, sem mistura com recicláveis."
        };
        var eletronico = new TipoResiduo
        {
            Nome = "Eletrônico",
            Categoria = "Especial",
            Reciclavel = true,
            Perigoso = true,
            OrientacaoDescarte = "Entregar em ponto especializado para logística reversa; não descartar em lixo comum."
        };

        context.TiposResiduo.AddRange(papel, plastico, vidro, metal, organico, eletronico);

        var vilaMariana = new PontoColeta
        {
            Nome = "Ecoponto Vila Mariana",
            Endereco = "Av. Lins de Vasconcelos, 1222 - Vila Mariana, São Paulo - SP",
            CapacidadeMaximaKg = 1000.00m,
            QuantidadeArmazenadaKg = 350.00m,
            Status = StatusPontoColeta.Ativo,
            DataCadastroUtc = now.AddDays(-60)
        };
        var pinheiros = new PontoColeta
        {
            Nome = "Ecoponto Pinheiros",
            Endereco = "Rua Teodoro Sampaio, 850 - Pinheiros, São Paulo - SP",
            CapacidadeMaximaKg = 800.00m,
            QuantidadeArmazenadaKg = 650.00m,
            Status = StatusPontoColeta.Ativo,
            DataCadastroUtc = now.AddDays(-45)
        };
        var tatuape = new PontoColeta
        {
            Nome = "Ecoponto Tatuapé",
            Endereco = "Rua Tuiuti, 1500 - Tatuapé, São Paulo - SP",
            CapacidadeMaximaKg = 600.00m,
            QuantidadeArmazenadaKg = 570.00m,
            Status = StatusPontoColeta.Lotado,
            DataCadastroUtc = now.AddDays(-40)
        };
        var santoAmaro = new PontoColeta
        {
            Nome = "Ecoponto Santo Amaro",
            Endereco = "Av. Adolfo Pinheiro, 900 - Santo Amaro, São Paulo - SP",
            CapacidadeMaximaKg = 1200.00m,
            QuantidadeArmazenadaKg = 180.00m,
            Status = StatusPontoColeta.Ativo,
            DataCadastroUtc = now.AddDays(-30)
        };
        var lapa = new PontoColeta
        {
            Nome = "Ecoponto Lapa",
            Endereco = "Rua Guaicurus, 420 - Lapa, São Paulo - SP",
            CapacidadeMaximaKg = 500.00m,
            QuantidadeArmazenadaKg = 200.00m,
            Status = StatusPontoColeta.Ativo,
            DataCadastroUtc = now.AddDays(-20)
        };

        context.PontosColeta.AddRange(vilaMariana, pinheiros, tatuape, santoAmaro, lapa);
        await context.SaveChangesAsync(cancellationToken);

        var depositos = new List<DepositoResiduo>
        {
            new() { PontoColetaId = vilaMariana.Id, TipoResiduoId = papel.Id, QuantidadeKg = 250.00m, DataHoraDepositoUtc = now.AddDays(-10), Observacoes = "Lote comercial de papelão triado" },
            new() { PontoColetaId = vilaMariana.Id, TipoResiduoId = plastico.Id, QuantidadeKg = 200.00m, DataHoraDepositoUtc = now.AddDays(-7), Observacoes = "Embalagens PET compactadas" },
            new() { PontoColetaId = pinheiros.Id, TipoResiduoId = vidro.Id, QuantidadeKg = 400.00m, DataHoraDepositoUtc = now.AddDays(-8), Observacoes = "Garrafas de vidro de estabelecimentos locais" },
            new() { PontoColetaId = pinheiros.Id, TipoResiduoId = metal.Id, QuantidadeKg = 300.00m, DataHoraDepositoUtc = now.AddDays(-5), Observacoes = "Latas de alumínio prensadas" },
            new() { PontoColetaId = tatuape.Id, TipoResiduoId = plastico.Id, QuantidadeKg = 380.00m, DataHoraDepositoUtc = now.AddDays(-6), Observacoes = "Plástico rígido e embalagens HDPE" },
            new() { PontoColetaId = tatuape.Id, TipoResiduoId = eletronico.Id, QuantidadeKg = 200.00m, DataHoraDepositoUtc = now.AddDays(-3), Observacoes = "Campanha de descarte de equipamentos eletrônicos" },
            new() { PontoColetaId = santoAmaro.Id, TipoResiduoId = organico.Id, QuantidadeKg = 500.00m, DataHoraDepositoUtc = now.AddDays(-4), Observacoes = "Resíduos orgânicos de feira livre" },
            new() { PontoColetaId = lapa.Id, TipoResiduoId = metal.Id, QuantidadeKg = 150.00m, DataHoraDepositoUtc = now.AddDays(-9), Observacoes = "Sucata metálica leve" },
            new() { PontoColetaId = lapa.Id, TipoResiduoId = papel.Id, QuantidadeKg = 120.00m, DataHoraDepositoUtc = now.AddDays(-2), Observacoes = "Papel branco de escritórios" }
        };

        var coletas = new List<ColetaResiduo>
        {
            new() { PontoColetaId = vilaMariana.Id, TipoResiduoId = papel.Id, QuantidadeColetadaKg = 100.00m, DataHoraColetaUtc = now.AddDays(-6), DestinacaoFinal = "Cooperativa ReciclaSP - Triagem", ResponsavelColeta = "Equipe EcoLog 01", Observacoes = "Retirada programada semanal" },
            new() { PontoColetaId = pinheiros.Id, TipoResiduoId = vidro.Id, QuantidadeColetadaKg = 50.00m, DataHoraColetaUtc = now.AddDays(-4), DestinacaoFinal = "Vidraria Circular Ltda", ResponsavelColeta = "Equipe EcoLog 02", Observacoes = "Coleta parcial de vidro" },
            new() { PontoColetaId = tatuape.Id, TipoResiduoId = plastico.Id, QuantidadeColetadaKg = 10.00m, DataHoraColetaUtc = now.AddDays(-2), DestinacaoFinal = "Cooperativa Zona Leste", ResponsavelColeta = "Equipe EcoLog 03", Observacoes = "Amostra para triagem" },
            new() { PontoColetaId = santoAmaro.Id, TipoResiduoId = organico.Id, QuantidadeColetadaKg = 320.00m, DataHoraColetaUtc = now.AddDays(-2), DestinacaoFinal = "Pátio de Compostagem Municipal", ResponsavelColeta = "Equipe BioSolo 01", Observacoes = "Encaminhado para compostagem" },
            new() { PontoColetaId = lapa.Id, TipoResiduoId = metal.Id, QuantidadeColetadaKg = 70.00m, DataHoraColetaUtc = now.AddDays(-5), DestinacaoFinal = "Metalúrgica Sustentável S/A", ResponsavelColeta = "Equipe EcoLog 02", Observacoes = "Retirada de lote metálico" }
        };

        var alertas = new List<AlertaAmbiental>
        {
            new()
            {
                PontoColetaId = pinheiros.Id,
                TipoAlerta = "CapacidadeAlta",
                Mensagem = "Ecoponto Pinheiros atingiu 81,25% da capacidade máxima (650 kg / 800 kg). Agendar coleta preventiva.",
                NivelSeveridade = NivelSeveridadeAlerta.Alta,
                Status = StatusAlerta.Aberto,
                DataCriacaoUtc = now.AddDays(-4)
            },
            new()
            {
                PontoColetaId = tatuape.Id,
                TipoAlerta = "CapacidadeCritica",
                Mensagem = "Ecoponto Tatuapé atingiu 95,00% da capacidade máxima (570 kg / 600 kg). Coleta urgente necessária.",
                NivelSeveridade = NivelSeveridadeAlerta.Critica,
                Status = StatusAlerta.Aberto,
                DataCriacaoUtc = now.AddDays(-2)
            },
            new()
            {
                PontoColetaId = tatuape.Id,
                TipoAlerta = "ResiduoPerigoso",
                Mensagem = "Volume elevado de resíduo eletrônico classificado como perigoso (200 kg) aguardando logística reversa.",
                NivelSeveridade = NivelSeveridadeAlerta.Alta,
                Status = StatusAlerta.EmAnalise,
                DataCriacaoUtc = now.AddDays(-2)
            },
            new()
            {
                PontoColetaId = lapa.Id,
                TipoAlerta = "CapacidadeAlta",
                Mensagem = "Alerta preventivo resolvido após retirada de lote metálico no Ecoponto Lapa.",
                NivelSeveridade = NivelSeveridadeAlerta.Media,
                Status = StatusAlerta.Resolvido,
                DataCriacaoUtc = now.AddDays(-7),
                DataResolucaoUtc = now.AddDays(-5)
            }
        };

        context.DepositosResiduo.AddRange(depositos);
        context.ColetasResiduo.AddRange(coletas);
        context.AlertasAmbientais.AddRange(alertas);

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seed demonstrativo concluído: {Tipos} tipos de resíduo, {Pontos} pontos de coleta, {Depositos} depósitos, {Coletas} coletas e {Alertas} alertas.",
            6, 5, depositos.Count, coletas.Count, alertas.Count);
    }

    /// <summary>
    /// Cria de forma idempotente os usuários demonstrativos fictícios (domínio example.test)
    /// exclusivamente em ambiente Development, lendo as senhas somente de variáveis de ambiente locais.
    /// </summary>
    public static async Task InitializeDemoUsersAsync(
        EcoTrackDbContext context,
        IPasswordHasher<Usuario> passwordHasher,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
        {
            logger.LogInformation(
                "Seed de usuários demonstrativos bloqueado fora do ambiente Development (ambiente atual: {Environment}).",
                environment.EnvironmentName);
            return;
        }

        var adminPassword = configuration["SeedData:DemoUsers:AdminPassword"];
        var operadorPassword = configuration["SeedData:DemoUsers:OperadorPassword"];

        var criados = 0;

        criados += await GarantirUsuarioDemonstrativoAsync(
            context,
            passwordHasher,
            nome: "Administrador EcoTrack",
            email: DemoAdminEmail,
            senhaPlana: adminPassword,
            perfil: PerfilUsuario.Admin,
            logger,
            cancellationToken);

        criados += await GarantirUsuarioDemonstrativoAsync(
            context,
            passwordHasher,
            nome: "Operador EcoTrack",
            email: DemoOperadorEmail,
            senhaPlana: operadorPassword,
            perfil: PerfilUsuario.Operador,
            logger,
            cancellationToken);

        if (criados > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Seed de usuários demonstrativos concluído com sucesso: {Criados} usuário(s) criado(s) em Development.",
                criados);
        }
        else
        {
            logger.LogInformation("Seed de usuários demonstrativos concluído: nenhuma alteração necessária.");
        }
    }

    private static async Task<int> GarantirUsuarioDemonstrativoAsync(
        EcoTrackDbContext context,
        IPasswordHasher<Usuario> passwordHasher,
        string nome,
        string email,
        string? senhaPlana,
        PerfilUsuario perfil,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var emailNormalizado = EmailNormalizer.Normalize(email);
        var existe = await context.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.EmailNormalizado == emailNormalizado, cancellationToken);

        if (existe)
        {
            return 0;
        }

        if (string.IsNullOrWhiteSpace(senhaPlana) ||
            senhaPlana.Trim().Length < 8 ||
            JwtOptionsValidator.EhPlaceholderOuFraca(senhaPlana))
        {
            logger.LogWarning(
                "Usuário demonstrativo de perfil {Perfil} não criado: variável de ambiente da senha ausente, curta ou com valor placeholder.",
                perfil);
            return 0;
        }

        var usuario = new Usuario
        {
            Nome = nome,
            Email = email.Trim().ToLowerInvariant(),
            EmailNormalizado = emailNormalizado,
            PerfilAcesso = perfil,
            Ativo = true
        };

        usuario.SenhaHash = passwordHasher.HashPassword(usuario, senhaPlana);
        context.Usuarios.Add(usuario);
        return 1;
    }
}
