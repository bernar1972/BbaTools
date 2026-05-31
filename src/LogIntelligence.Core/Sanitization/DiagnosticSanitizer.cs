using System.Text.RegularExpressions;
using LogIntelligence.Core.Contracts;

namespace LogIntelligence.Core.Sanitization;

/// <summary>
/// Applies mandatory privacy-safe sanitization before diagnostics leave the logging path.
/// </summary>
public sealed class DiagnosticSanitizer
{
    private static readonly Regex EmailExpression = new(
        @"\b[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex BearerExpression = new(
        @"\bBearer\s+[A-Z0-9\-._~+/]+=*\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex SecretAssignmentExpression = new(
        @"\b(password|pwd|secret|token|api[-_ ]?key|client[-_ ]?secret|authorization)\b\s*[:=]\s*([^;,\s]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly SanitizationPolicy policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagnosticSanitizer"/> class.
    /// </summary>
    /// <param name="policy">The sanitization policy.</param>
    public DiagnosticSanitizer(SanitizationPolicy policy)
    {
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
        this.policy.Validate();
    }

    /// <summary>
    /// Sanitizes a diagnostic envelope for outbound analysis and export.
    /// </summary>
    /// <param name="envelope">The source envelope.</param>
    /// <returns>A sanitized copy of the envelope.</returns>
    public DiagnosticEnvelope Sanitize(DiagnosticEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (!policy.Enabled)
        {
            return envelope;
        }

        return new DiagnosticEnvelope(
            eventId: envelope.EventId,
            occurredAtUtc: envelope.OccurredAtUtc,
            severity: envelope.Severity,
            messageTemplate: SanitizeText(envelope.MessageTemplate),
            exceptionSummary: SanitizeText(envelope.ExceptionSummary),
            correlationId: envelope.CorrelationId,
            sanitizedProperties: SanitizeProperties(envelope.SanitizedProperties));
    }

    private IReadOnlyDictionary<string, string?> SanitizeProperties(IReadOnlyDictionary<string, string?> properties)
    {
        var sanitized = new Dictionary<string, string?>(properties.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in properties)
        {
            sanitized[pair.Key] = SanitizeProperty(pair.Key, pair.Value);
        }

        return sanitized;
    }

    private string? SanitizeProperty(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (IsSensitiveField(key))
        {
            return policy.RedactionToken;
        }

        if (IsEmailField(key))
        {
            return policy.EmailRedactionToken;
        }

        return SanitizeText(value);
    }

    private string? SanitizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var sanitized = EmailExpression.Replace(value, policy.EmailRedactionToken);
        sanitized = BearerExpression.Replace(sanitized, $"Bearer {policy.RedactionToken}");
        sanitized = SecretAssignmentExpression.Replace(
            sanitized,
            match => $"{match.Groups[1].Value}={policy.RedactionToken}");

        if (sanitized.Length > policy.MaxValueLength)
        {
            sanitized = $"{sanitized[..policy.MaxValueLength]}…";
        }

        return sanitized;
    }

    private bool IsEmailField(string key)
    {
        return key.Contains("email", StringComparison.OrdinalIgnoreCase) ||
               key.Contains("mail", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsSensitiveField(string key)
    {
        return policy.SensitiveFieldNames.Any(
            fragment => key.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }
}
