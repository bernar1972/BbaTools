import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DiagnosticsPage } from './diagnostics-page';
import { DiagnosticFileLoaderService } from '@core/services/diagnostic-file-loader.service';
import { DiagnosticsStoreService } from '../../services/diagnostics-store.service';

describe('DiagnosticsPage', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DiagnosticsPage],
      providers: [provideZonelessChangeDetection()],
    }).compileComponents();
  });

  it('should create the component', () => {
    const fixture = TestBed.createComponent(DiagnosticsPage);
    const component = fixture.componentInstance;
    expect(component).toBeTruthy();
  });

  it('should inject required services', () => {
    const fixture = TestBed.createComponent(DiagnosticsPage);
    const component = fixture.componentInstance;
    expect(component['fileLoader']).toBeTruthy();
    expect(component['store']).toBeTruthy();
  });

  it('should have initial state with no records', () => {
    const fixture = TestBed.createComponent(DiagnosticsPage);
    const component = fixture.componentInstance;
    const store = TestBed.inject(DiagnosticsStoreService);

    expect(store.hasRecords()).toBeFalse();
    expect(store.recordsCount()).toBe(0);
  });
});
