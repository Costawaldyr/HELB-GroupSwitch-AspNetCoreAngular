import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';
import { USER_ROLE } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { catchError, finalize, forkJoin, from, map, mergeMap, Observable, of, retry } from 'rxjs';
import { ChangeRequestStore } from '../../../core/requests/change-request-store';
import { ChangeRequestsService, RequestAnalysisDto } from '../../../core/requests/change-requests.service';
import { compareTimetable, TimetableComparison } from '../../../core/requests/timetable-comparison';

const PAGE_SIZE = 10;
const ALL_BLOCKS = '';
const BATCH_CONCURRENCY = 3;
const AI_RETRY_COUNT = 2;
const AI_RETRY_DELAY_MS = 1500;

export interface RequestBatchResult {
  readonly requestId: number;
  // null when the timetable check failed: unknown, never "no conflict".
  readonly comparison: TimetableComparison | null;
  readonly currentOverlaps: number | null;
  readonly targetOverlaps: number | null;
  // null when the AI is unavailable; ordinary management stays possible.
  readonly analysis: RequestAnalysisDto | null;
}

type SortOrder = 'newest' | 'oldest';

@Component({
  selector: 'app-requests-page',
  imports: [DatePipe, RouterLink],
  templateUrl: './requests-page.html',
  styleUrl: './requests-page.css',
})
export class RequestsPage {
  private readonly authService = inject(AuthService);
  private readonly changeRequestsService = inject(ChangeRequestsService);
  protected readonly store = inject(ChangeRequestStore);

  protected readonly paths = APP_PATHS;
  // Set by the request detail page after a decision.
  protected readonly flashMessage: string | null = history.state?.message ?? null;
  protected readonly isAdmin = computed(() => this.authService.session()?.role === USER_ROLE.Admin);

  protected readonly searchText = signal('');
  protected readonly blockFilter = signal(ALL_BLOCKS);
  protected readonly sortOrder = signal<SortOrder>('newest');
  private readonly requestedPage = signal(1);

  protected readonly blockNames = computed(() =>
    [...new Set(this.store.pending().map((request) => request.blockName))].sort(),
  );

  protected readonly filtered = computed(() => {
    const search = this.searchText().trim().toLowerCase();
    const block = this.blockFilter();
    const direction = this.sortOrder() === 'newest' ? -1 : 1;

    return this.store
      .pending()
      .filter((request) => block === ALL_BLOCKS || request.blockName === block)
      .filter((request) => search === '' || request.studentName.toLowerCase().includes(search))
      .sort((a, b) => direction * a.createdAtUtc.localeCompare(b.createdAtUtc));
  });

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil(this.filtered().length / PAGE_SIZE)),
  );
  protected readonly currentPage = computed(() => Math.min(this.requestedPage(), this.pageCount()));
  protected readonly visible = computed(() => {
    const start = (this.currentPage() - 1) * PAGE_SIZE;
    return this.filtered().slice(start, start + PAGE_SIZE);
  });
  protected readonly rangeStart = computed(() =>
    this.filtered().length === 0 ? 0 : (this.currentPage() - 1) * PAGE_SIZE + 1,
  );
  protected readonly rangeEnd = computed(
    () => (this.currentPage() - 1) * PAGE_SIZE + this.visible().length,
  );

  // Batch analysis: the deterministic timetable check and the AI reading of the reason run for every pending request.
  // Each part fails independently; the AI never decides, the comparison is computed from validated overlaps.
  protected readonly batchResults = signal<ReadonlyMap<number, RequestBatchResult>>(new Map());
  protected readonly isAnalyzingAll = signal(false);
  protected readonly analyzedCount = signal(0);
  protected readonly batchSummary = computed(() => {
    const results = [...this.batchResults().values()];
    const verdicts = results.map((result) => (result.comparison === null ? 'Unknown' : result.comparison.verdict));
    return {
      total: results.length,
      worse: verdicts.filter((verdict) => verdict === 'Worse').length,
      compatible: verdicts.filter((verdict) => verdict === 'NoOverlap' || verdict === 'Better').length,
      same: verdicts.filter((verdict) => verdict === 'Same').length,
      unknown: verdicts.filter((verdict) => verdict === 'Unknown').length,
    };
  });

  constructor() {
    if (this.isAdmin()) {
      this.store.refresh();
    }
  }

  protected analyzeAll(): void {
    const requests = this.store.pending();
    if (requests.length === 0 || this.isAnalyzingAll()) {
      return;
    }

    this.isAnalyzingAll.set(true);
    this.analyzedCount.set(0);
    this.batchResults.set(new Map());

    from(requests)
      .pipe(
        mergeMap((request) => this.analyzeOne(request.id), BATCH_CONCURRENCY),
        finalize(() => this.isAnalyzingAll.set(false)),
      )
      .subscribe((result) => {
        this.batchResults.update((current) => new Map(current).set(result.requestId, result));
        this.analyzedCount.update((count) => count + 1);
      });
  }

  protected resultOf(requestId: number): RequestBatchResult | null {
    return this.batchResults().get(requestId) ?? null;
  }

  protected verdictLabel(result: RequestBatchResult): string {
    switch (result.comparison?.verdict) {
      case 'NoOverlap':
        return 'No overlap';
      case 'Better':
        return 'Fewer overlaps';
      case 'Same':
        return 'Same overlaps';
      case 'Worse':
        return 'More overlaps';
      default:
        return 'Unknown';
    }
  }

  private analyzeOne(requestId: number): Observable<RequestBatchResult> {
    return forkJoin({
      timetable: this.changeRequestsService.checkTimetable(requestId).pipe(catchError(() => of(null))),
      // The provider may answer 503 under load: retry twice with a pause before giving up (ordinary management never needs the AI).
      analysis: this.changeRequestsService.analyze(requestId).pipe(
        retry({ count: AI_RETRY_COUNT, delay: AI_RETRY_DELAY_MS }),
        catchError(() => of(null)),
      ),
    }).pipe(
      map(({ timetable, analysis }) => ({
        requestId,
        comparison: timetable === null ? null : compareTimetable(timetable),
        // Counts are meaningless when coverage is unknown (a missing timetable is not "0 overlaps").
        currentOverlaps: timetable === null || compareTimetable(timetable).verdict === 'Unknown' ? null : timetable.current.check.overlapCount,
        targetOverlaps: timetable === null || compareTimetable(timetable).verdict === 'Unknown' ? null : timetable.target.check.overlapCount,
        analysis,
      })),
    );
  }

  protected onSearch(value: string): void {
    this.searchText.set(value);
    this.requestedPage.set(1);
  }

  protected onBlockFilter(value: string): void {
    this.blockFilter.set(value);
    this.requestedPage.set(1);
  }

  protected onSort(value: string): void {
    this.sortOrder.set(value === 'oldest' ? 'oldest' : 'newest');
    this.requestedPage.set(1);
  }

  protected goToPage(offset: number): void {
    this.requestedPage.set(this.currentPage() + offset);
  }
}
