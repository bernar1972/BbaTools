import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatCardModule } from '@angular/material/card';
import { MatListModule } from '@angular/material/list';
import { MatChipsModule } from '@angular/material/chips';
import { DiagnosticFileLoaderService } from '@core/services/diagnostic-file-loader.service';
import { DiagnosticsStoreService } from '../../services/diagnostics-store.service';

/**
 * Main diagnostics page component.
 * Allows users to load NDJSON diagnostic files and browse enriched diagnosis.
 */
@Component({
  selector: 'app-diagnostics-page',
  imports: [
    CommonModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatCardModule,
    MatListModule,
    MatChipsModule,
  ],
  templateUrl: './diagnostics-page.html',
  styleUrl: './diagnostics-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DiagnosticsPage {
  private readonly fileLoader = inject(DiagnosticFileLoaderService);
  private readonly store = inject(DiagnosticsStoreService);

  readonly records = this.store.records;
  readonly selectedRecord = this.store.selectedRecord;
  readonly isLoading = this.store.isLoading;
  readonly error = this.store.error;
  readonly hasRecords = this.store.hasRecords;
  readonly recordsCount = this.store.recordsCount;

  // Expose Object for template use
  readonly Object = Object;

  /**
   * Handles file selection from the file input.
   * @param event The file input change event
   */
  async onFileSelected(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];

    if (file === undefined) {
      return;
    }

    this.store.setLoading(true);
    this.store.setError(null);

    try {
      const records = await this.fileLoader.loadFromFile(file);
      this.store.setRecords(records);

      if (records.length === 0) {
        this.store.setError('No valid diagnostic records found in the file.');
      }
    } catch (error) {
      const errorMessage = error instanceof Error ? error.message : 'Unknown error occurred';
      this.store.setError(`Failed to load file: ${errorMessage}`);
    } finally {
      this.store.setLoading(false);
      input.value = '';
    }
  }

  /**
   * Selects a diagnostic record for detailed view.
   * @param recordId The record ID to select
   */
  selectRecord(recordId: string): void {
    this.store.selectRecord(recordId);
  }

  /**
   * Clears all loaded records and resets the view.
   */
  clearRecords(): void {
    this.store.clear();
  }

  /**
   * Gets the severity badge color class for Tailwind styling.
   * @param severity The severity level
   * @returns Tailwind color classes
   */
  getSeverityColorClass(severity: string): string {
    switch (severity.toLowerCase()) {
      case 'error':
        return 'bg-red-100 text-red-800';
      case 'warning':
        return 'bg-yellow-100 text-yellow-800';
      case 'information':
        return 'bg-blue-100 text-blue-800';
      default:
        return 'bg-gray-100 text-gray-800';
    }
  }

  /**
   * Formats a date string for display.
   * @param dateString ISO 8601 date string
   * @returns Formatted date string
   */
  formatDate(dateString: string): string {
    try {
      return new Date(dateString).toLocaleString();
    } catch {
      return dateString;
    }
  }
}

