namespace EcoTrack.API.Security;

public static class EmailNormalizer
{
    public static string Normalize(string email)
    {
        return string.IsNullOrWhiteSpace(email)
            ? string.Empty
            : email.Trim().ToUpperInvariant();
    }
}
