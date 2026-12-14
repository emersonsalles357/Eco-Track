namespace EcoTrack.API.ViewModels;

public class ApiStatusViewModel
{
    public string Application { get; init; } = "EcoTrack.API";
    public string Milestone { get; init; } = "M5 - Entrega Final";
    public string Environment { get; init; } = string.Empty;
    public DateTime ServerTimeUtc { get; init; } = DateTime.UtcNow;
    public string Status { get; init; } = "Operational";
}
