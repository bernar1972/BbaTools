import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DiagnosticsStoreService } from './diagnostics-store.service';
import { CanonicalDiagnosticRecord } from '@core/models';

describe('DiagnosticsStoreService', () => {
  let service: DiagnosticsStoreService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    service = TestBed.inject(DiagnosticsStoreService);
  });

  it('should create the service', () => {
    expect(service).toBeTruthy();
  });

  it('should initialize with empty records', () => {
    expect(service.records()).toEqual([]);
    expect(service.recordsCount()).toBe(0);
    expect(service.hasRecords()).toBeFalse();
  });

  it('should set and retrieve records', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
      createMockRecord('rec-002', 'Warning'),
    ];

    service.setRecords(mockRecords);

    expect(service.records()).toEqual(mockRecords);
    expect(service.recordsCount()).toBe(2);
    expect(service.hasRecords()).toBeTrue();
  });

  it('should select a record by ID', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
      createMockRecord('rec-002', 'Warning'),
    ];

    service.setRecords(mockRecords);
    service.selectRecord('rec-001');

    expect(service.selectedRecordId()).toBe('rec-001');
    expect(service.selectedRecord()?.recordId).toBe('rec-001');
  });

  it('should return null when selected record does not exist', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
    ];

    service.setRecords(mockRecords);
    service.selectRecord('rec-999');

    expect(service.selectedRecord()).toBeNull();
  });

  it('should filter error records', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
      createMockRecord('rec-002', 'Warning'),
      createMockRecord('rec-003', 'Error'),
    ];

    service.setRecords(mockRecords);

    expect(service.errorRecords().length).toBe(2);
  });

  it('should filter warning records', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
      createMockRecord('rec-002', 'Warning'),
      createMockRecord('rec-003', 'Warning'),
    ];

    service.setRecords(mockRecords);

    expect(service.warningRecords().length).toBe(2);
  });

  it('should manage loading state', () => {
    expect(service.isLoading()).toBeFalse();

    service.setLoading(true);
    expect(service.isLoading()).toBeTrue();

    service.setLoading(false);
    expect(service.isLoading()).toBeFalse();
  });

  it('should manage error state', () => {
    expect(service.error()).toBeNull();

    service.setError('Test error');
    expect(service.error()).toBe('Test error');

    service.setError(null);
    expect(service.error()).toBeNull();
  });

  it('should clear all state', () => {
    const mockRecords: CanonicalDiagnosticRecord[] = [
      createMockRecord('rec-001', 'Error'),
    ];

    service.setRecords(mockRecords);
    service.selectRecord('rec-001');
    service.setLoading(true);
    service.setError('Test error');

    service.clear();

    expect(service.records()).toEqual([]);
    expect(service.selectedRecordId()).toBeNull();
    expect(service.isLoading()).toBeFalse();
    expect(service.error()).toBeNull();
  });
});

function createMockRecord(
  recordId: string,
  severity: string
): CanonicalDiagnosticRecord {
  return {
    schemaVersion: '1.0',
    recordId,
    envelope: {
      eventId: `evt-${recordId}`,
      occurredAtUtc: '2026-05-29T19:00:00Z',
      severity,
      messageTemplate: `Test message for ${recordId}`,
      exceptionSummary: null,
      correlationId: `corr-${recordId}`,
      sanitizedProperties: {},
    },
    insight: null,
    processingMetadata: {},
  };
}
