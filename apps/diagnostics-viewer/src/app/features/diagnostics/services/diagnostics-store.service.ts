import { Injectable, signal, computed } from '@angular/core';
import { CanonicalDiagnosticRecord } from '@core/models';

/**
 * Signal-based store for managing diagnostic records state.
 * Follows repository governance for signals-first state management.
 */
@Injectable({
  providedIn: 'root'
})
export class DiagnosticsStoreService {
  private readonly _records = signal<readonly CanonicalDiagnosticRecord[]>([]);
  private readonly _selectedRecordId = signal<string | null>(null);
  private readonly _isLoading = signal<boolean>(false);
  private readonly _error = signal<string | null>(null);

  /**
   * All loaded diagnostic records.
   */
  readonly records = this._records.asReadonly();

  /**
   * Currently selected record ID.
   */
  readonly selectedRecordId = this._selectedRecordId.asReadonly();

  /**
   * Loading state.
   */
  readonly isLoading = this._isLoading.asReadonly();

  /**
   * Error message if loading failed.
   */
  readonly error = this._error.asReadonly();

  /**
   * Computed: Currently selected record.
   */
  readonly selectedRecord = computed(() => {
    const id = this._selectedRecordId();
    if (id === null) {
      return null;
    }
    return this._records().find(r => r.recordId === id) ?? null;
  });

  /**
   * Computed: Records count.
   */
  readonly recordsCount = computed(() => this._records().length);

  /**
   * Computed: Has any records loaded.
   */
  readonly hasRecords = computed(() => this._records().length > 0);

  /**
   * Computed: Error records (records without insight).
   */
  readonly errorRecords = computed(() =>
    this._records().filter(r => r.envelope.severity === 'Error')
  );

  /**
   * Computed: Warning records.
   */
  readonly warningRecords = computed(() =>
    this._records().filter(r => r.envelope.severity === 'Warning')
  );

  /**
   * Sets the loaded diagnostic records.
   * @param records The records to set
   */
  setRecords(records: readonly CanonicalDiagnosticRecord[]): void {
    this._records.set(records);
    this._error.set(null);
  }

  /**
   * Selects a record by ID.
   * @param recordId The record ID to select
   */
  selectRecord(recordId: string | null): void {
    this._selectedRecordId.set(recordId);
  }

  /**
   * Sets loading state.
   * @param isLoading The loading state
   */
  setLoading(isLoading: boolean): void {
    this._isLoading.set(isLoading);
  }

  /**
   * Sets error message.
   * @param error The error message
   */
  setError(error: string | null): void {
    this._error.set(error);
  }

  /**
   * Clears all records and state.
   */
  clear(): void {
    this._records.set([]);
    this._selectedRecordId.set(null);
    this._error.set(null);
    this._isLoading.set(false);
  }
}

