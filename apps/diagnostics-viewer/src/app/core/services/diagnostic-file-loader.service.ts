import { Injectable } from '@angular/core';
import { CanonicalDiagnosticRecord } from '@core/models';

/**
 * Service responsible for loading and parsing NDJSON diagnostic files client-side.
 */
@Injectable({
  providedIn: 'root'
})
export class DiagnosticFileLoaderService {
  /**
   * Loads and parses a diagnostic file in NDJSON format.
   * @param file The file to load
   * @returns Promise resolving to an array of canonical diagnostic records
   */
  async loadFromFile(file: File): Promise<readonly CanonicalDiagnosticRecord[]> {
    const content = await this.readFileAsText(file);
    return this.parseNdjson(content);
  }

  /**
   * Reads a file as text content.
   * @param file The file to read
   * @returns Promise resolving to the file content as a string
   */
  private readFileAsText(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();

      reader.onload = (event) => {
        const result = event.target?.result;
        if (typeof result === 'string') {
          resolve(result);
        } else {
          reject(new Error('File content is not a string'));
        }
      };

      reader.onerror = () => {
        reject(new Error('Failed to read file'));
      };

      reader.readAsText(file);
    });
  }

  /**
   * Parses NDJSON content into an array of canonical diagnostic records.
   * Filters out malformed lines and empty lines.
   * @param content The NDJSON content
   * @returns Array of parsed records
   */
  private parseNdjson(content: string): readonly CanonicalDiagnosticRecord[] {
    const lines = content.split('\n');
    const records: CanonicalDiagnosticRecord[] = [];

    for (const line of lines) {
      const trimmedLine = line.trim();

      if (trimmedLine === '') {
        continue;
      }

      try {
        const record = JSON.parse(trimmedLine) as CanonicalDiagnosticRecord;

        if (this.isValidRecord(record)) {
          records.push(record);
        }
      } catch (error) {
        console.warn('Failed to parse NDJSON line, skipping:', error);
      }
    }

    return records;
  }

  /**
   * Validates that a parsed object matches the canonical record structure.
   * @param record The record to validate
   * @returns True if valid, false otherwise
   */
  private isValidRecord(record: unknown): record is CanonicalDiagnosticRecord {
    if (typeof record !== 'object' || record === null) {
      return false;
    }

    const r = record as Partial<CanonicalDiagnosticRecord>;

    return (
      typeof r.schemaVersion === 'string' &&
      typeof r.recordId === 'string' &&
      typeof r.envelope === 'object' &&
      r.envelope !== null &&
      typeof (r.envelope as { eventId?: unknown }).eventId === 'string'
    );
  }
}

