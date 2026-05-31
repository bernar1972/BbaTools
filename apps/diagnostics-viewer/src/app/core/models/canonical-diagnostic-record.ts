import { DiagnosticEnvelope } from './diagnostic-envelope';
import { DiagnosticInsight } from './diagnostic-insight';

/**
 * Represents the canonical, versioned record exported for downstream consumers and local diagnostics review.
 * TypeScript mirror of LogIntelligence.Core.Contracts.CanonicalDiagnosticRecord
 */
export interface CanonicalDiagnosticRecord {
  /**
   * The canonical schema version.
   */
  readonly schemaVersion: string;

  /**
   * The unique record identifier.
   */
  readonly recordId: string;

  /**
   * The sanitized source envelope.
   */
  readonly envelope: DiagnosticEnvelope;

  /**
   * The optional analyzer insight.
   */
  readonly insight?: DiagnosticInsight | null;

  /**
   * Additional processing metadata for export and diagnostics.
   */
  readonly processingMetadata: Record<string, string | null>;
}

