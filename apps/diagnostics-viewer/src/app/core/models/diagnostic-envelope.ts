/**
 * Represents a sanitized diagnostic event that can move through policy evaluation, analysis, and export.
 * TypeScript mirror of LogIntelligence.Core.Contracts.DiagnosticEnvelope
 */
export interface DiagnosticEnvelope {
  /**
   * A stable identifier emitted by the source application.
   */
  readonly eventId: string;

  /**
   * The UTC timestamp for the source event (ISO 8601 string).
   */
  readonly occurredAtUtc: string;

  /**
   * The normalized severity level.
   */
  readonly severity: string;

  /**
   * The sanitized message template or rendered message summary.
   */
  readonly messageTemplate: string;

  /**
   * The sanitized exception summary, when available.
   */
  readonly exceptionSummary?: string | null;

  /**
   * The correlation identifier propagated with the event, when available.
   */
  readonly correlationId?: string | null;

  /**
   * The sanitized structured properties attached to the event.
   */
  readonly sanitizedProperties: Record<string, string | null>;
}

