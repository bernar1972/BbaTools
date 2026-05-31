import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DiagnosticFileLoaderService } from './diagnostic-file-loader.service';
import { CanonicalDiagnosticRecord } from '@core/models';

describe('DiagnosticFileLoaderService', () => {
  let service: DiagnosticFileLoaderService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideZonelessChangeDetection()],
    });
    service = TestBed.inject(DiagnosticFileLoaderService);
  });

  it('should create the service', () => {
    expect(service).toBeTruthy();
  });

  it('should parse valid NDJSON file content', async () => {
    const ndjsonContent = `{"schemaVersion":"1.0","recordId":"rec-001","envelope":{"eventId":"evt-001","occurredAtUtc":"2026-05-29T19:00:00Z","severity":"Error","messageTemplate":"Test error","exceptionSummary":null,"correlationId":"corr-001","sanitizedProperties":{}},"insight":{"summary":"Test insight","probableCause":"Test cause","suggestedFix":"Test fix","confidence":0.8,"fingerprint":"fp-001","provider":"test","analyzedAtUtc":"2026-05-29T19:00:00Z"},"processingMetadata":{}}
{"schemaVersion":"1.0","recordId":"rec-002","envelope":{"eventId":"evt-002","occurredAtUtc":"2026-05-29T19:01:00Z","severity":"Warning","messageTemplate":"Test warning","exceptionSummary":null,"correlationId":"corr-002","sanitizedProperties":{}},"insight":null,"processingMetadata":{}}`;

    const file = new File([ndjsonContent], 'test.ndjson', { type: 'application/x-ndjson' });
    const records = await service.loadFromFile(file);

    expect(records.length).toBe(2);
    expect(records[0].recordId).toBe('rec-001');
    expect(records[0].envelope.severity).toBe('Error');
    expect(records[0].insight?.summary).toBe('Test insight');
    expect(records[1].recordId).toBe('rec-002');
    expect(records[1].envelope.severity).toBe('Warning');
    expect(records[1].insight).toBeNull();
  });

  it('should filter out malformed lines', async () => {
    const ndjsonContent = `{"schemaVersion":"1.0","recordId":"rec-001","envelope":{"eventId":"evt-001","occurredAtUtc":"2026-05-29T19:00:00Z","severity":"Error","messageTemplate":"Test","exceptionSummary":null,"correlationId":"corr-001","sanitizedProperties":{}},"insight":null,"processingMetadata":{}}
invalid json line
{"schemaVersion":"1.0","recordId":"rec-002","envelope":{"eventId":"evt-002","occurredAtUtc":"2026-05-29T19:01:00Z","severity":"Warning","messageTemplate":"Test","exceptionSummary":null,"correlationId":"corr-002","sanitizedProperties":{}},"insight":null,"processingMetadata":{}}`;

    const file = new File([ndjsonContent], 'test.ndjson', { type: 'application/x-ndjson' });
    const records = await service.loadFromFile(file);

    expect(records.length).toBe(2);
    expect(records[0].recordId).toBe('rec-001');
    expect(records[1].recordId).toBe('rec-002');
  });

  it('should handle empty file', async () => {
    const file = new File([''], 'empty.ndjson', { type: 'application/x-ndjson' });
    const records = await service.loadFromFile(file);

    expect(records.length).toBe(0);
  });

  it('should handle file with only whitespace lines', async () => {
    const ndjsonContent = `

  `;
    const file = new File([ndjsonContent], 'whitespace.ndjson', { type: 'application/x-ndjson' });
    const records = await service.loadFromFile(file);

    expect(records.length).toBe(0);
  });
});
