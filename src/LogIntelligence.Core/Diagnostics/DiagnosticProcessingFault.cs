namespace LogIntelligence.Core.Diagnostics;

/// <summary>
/// Captures fail-open processing faults without re-throwing them into the caller logging path.
/// </summary>
/// <param name="Stage">The failing processing stage.</param>
/// <param name="Message">A concise diagnostic message.</param>
/// <param name="ExceptionType">The exception type, when available.</param>
/// <param name="OccurredAtUtc">The UTC timestamp for the fault.</param>
/// <param name="CorrelationId">The related correlation identifier, when available.</param>
/// <param name="RecordId">The related canonical record identifier, when available.</param>
public sealed record DiagnosticProcessingFault(
    string Stage,
    string Message,
    string ExceptionType,
    DateTimeOffset OccurredAtUtc,
    string? CorrelationId,
    string? RecordId);
