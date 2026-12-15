import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { DocumentItem, DocumentStatus } from '../core/api.models';
import { Documents, POLL_INTERVAL_MS, documentStats } from './documents';
import { DocumentsService } from './documents.service';

function documentWith(status: DocumentStatus): DocumentItem {
  return {
    id: 'd1',
    fileName: 'faq.txt',
    contentType: 'text/plain',
    sizeBytes: 2048,
    status,
    error: null,
    uploadedAt: '2026-12-08T10:00:00Z',
    processedAt: null,
  };
}

describe('Documents', () => {
  let list: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    vi.useFakeTimers();
    list = vi.fn();
    TestBed.configureTestingModule({
      imports: [Documents],
      providers: [{ provide: DocumentsService, useValue: { list } }],
    });
  });

  afterEach(() => vi.useRealTimers());

  it('polls while a document is processing and stops when it is ready', async () => {
    list
      .mockReturnValueOnce(of([documentWith('Processing')]))
      .mockReturnValue(of([documentWith('Ready')]));

    const fixture = TestBed.createComponent(Documents);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(0);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.status')?.textContent?.trim()).toBe('Processing');

    await vi.advanceTimersByTimeAsync(POLL_INTERVAL_MS);
    fixture.detectChanges();
    expect(element.querySelector('.status')?.textContent?.trim()).toBe('Ready');

    await vi.advanceTimersByTimeAsync(POLL_INTERVAL_MS * 3);
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('counts documents by status and sums their size', () => {
    const stats = documentStats([
      documentWith('Ready'),
      documentWith('Ready'),
      documentWith('Processing'),
      documentWith('Pending'),
      documentWith('Failed'),
    ]);

    expect(stats).toEqual({ total: 5, ready: 2, inProgress: 2, failed: 1, totalKb: 10 });
  });

  it('shows the empty state', async () => {
    list.mockReturnValue(of([]));

    const fixture = TestBed.createComponent(Documents);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(0);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.empty')?.textContent).toContain(
      'No documents yet',
    );
  });
});
