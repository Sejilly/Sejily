namespace Sejily.API.Data;

/// <summary>
/// Decides if the demo/test rows in the seed migrations should be written.
/// They are written only when the app runs in the Development environment, so a Production
/// database never receives test doctors, patients or workplaces.
/// Example: the API runs with ASPNETCORE_ENVIRONMENT=Production (or the variable is not set):
/// the seed migrations still run, but they do nothing.
/// </summary>
public static class DevelopmentSeedGuard
{
    public static bool ShouldSeed()
    {
        var environment =
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        return string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);
    }
}
