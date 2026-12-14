namespace EcoTrack.API.Security;

public static class EcoTrackRoles
{
    public const string Admin = "Admin";
    public const string Operador = "Operador";
}

public static class EcoTrackPolicies
{
    public const string OperacaoEsg = "OperacaoEsg";
    public const string SomenteAdmin = "SomenteAdmin";
}

public static class RateLimitPolicies
{
    public const string Login = "LoginRateLimit";
}
