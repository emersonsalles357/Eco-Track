namespace EcoTrack.API.Models;

public enum StatusPontoColeta
{
    Ativo = 1,
    Inativo = 2,
    Manutencao = 3,
    Lotado = 4
}

public enum NivelSeveridadeAlerta
{
    Baixa = 1,
    Media = 2,
    Alta = 3,
    Critica = 4
}

public enum StatusAlerta
{
    Aberto = 1,
    EmAnalise = 2,
    Resolvido = 3
}

public enum PerfilUsuario
{
    Admin = 1,
    Operador = 2,
    Auditor = 3
}
