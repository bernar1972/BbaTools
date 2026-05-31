namespace LogIntelligence.Core.Contracts;

/// <summary>
/// Provides canonical severity normalization across logging providers.
/// </summary>
public static class DiagnosticSeverity
{
    public static string Normalize(string severity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(severity);

        return severity.Trim().ToLowerInvariant() switch
        {
            "verbose" or "trace" => "Trace",
            "debug" => "Debug",
            "info" or "information" => "Information",
            "warn" or "warning" => "Warning",
            "error" => "Error",
            "critical" or "fatal" => "Critical",
            _ => severity.Trim()
        };
    }
}
