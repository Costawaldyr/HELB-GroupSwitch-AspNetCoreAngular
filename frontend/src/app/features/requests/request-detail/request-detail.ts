import { DatePipe } from '@angular/common';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';
import { ChangeRequestStore } from '../../../core/requests/change-request-store';
import {
  CandidateSolutionsDto,
  ChangeRequestsService,
  RequestAnalysisDto,
  RequestTimetableDto,
  TimetableStatus,
} from '../../../core/requests/change-requests.service';
import { compareTimetable } from '../../../core/requests/timetable-comparison';

import { ScheduledSession } from '../../hyperplanning/hyperplanning.models';
import { Timetable } from '../../hyperplanning/timetable/timetable';

type Decision = 'approve' | 'reject';

const TIME_PAD = 2;

function timeText(date: Date): string {
  return `${String(date.getHours()).padStart(TIME_PAD, '0')}:${String(date.getMinutes()).padStart(TIME_PAD, '0')}`;
}

// Date (yyyy-mm-dd) of the Monday of the week containing the given moment, in local time.
function mondayKey(value: string): string {
  const date = new Date(value);
  const daysSinceMonday = (date.getDay() + 6) % 7;
  const monday = new Date(date.getFullYear(), date.getMonth(), date.getDate() - daysSinceMonday);
  return `${monday.getFullYear()}-${String(monday.getMonth() + 1).padStart(TIME_PAD, '0')}-${String(monday.getDate()).padStart(TIME_PAD, '0')}`;
}

function toConflictSession(id: number, title: string, start: string, end: string, label: string): ScheduledSession {
  const startDate = new Date(start);
  return {
    id,
    title,
    teacher: '',
    studyBlockNumber: 0,
    groupName: label,
    subGroupName: null,
    room: label,
    dayOfWeek: startDate.getDay(),
    startTime: timeText(startDate),
    endTime: timeText(new Date(end)),
    hasConflict: true,
  };
}

const DECISION_MESSAGES: Record<Decision, string> = {
  approve: 'Request approved: the assignment has been changed.',
  reject: 'Request rejected.',
};

@Component({
  selector: 'app-request-detail',
  imports: [DatePipe, RouterLink, Timetable],
  templateUrl: './request-detail.html',
  styleUrl: './request-detail.css',
})
export class RequestDetail {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly store = inject(ChangeRequestStore);
  private readonly changeRequestsService = inject(ChangeRequestsService);

  protected readonly paths = APP_PATHS;
  protected readonly isSaving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly hasLoaded = this.store.hasLoaded;

  // Optional AI help: it only explains the free-text reason, the decision stays with the coordinator.
  protected readonly analysis = signal<RequestAnalysisDto | null>(null);
  protected readonly isAnalyzing = signal(false);
  protected readonly analysisError = signal<string | null>(null);

  // Candidate solutions (direct move or swap cycle), each re-checked deterministically by the backend.
  protected readonly solutions = signal<CandidateSolutionsDto | null>(null);
  protected readonly isSearchingSolutions = signal(false);
  protected readonly solutionsError = signal<string | null>(null);

  protected readonly request = computed(() => {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    return this.store.pending().find((request) => request.id === id) ?? null;
  });

  constructor() {
    this.store.refresh();
  }

  // Deterministic check by the backend (C# rules over Hyperplanning data); independent from the AI call.
  protected readonly timetable = signal<RequestTimetableDto | null>(null);
  protected readonly timetableError = signal<string | null>(null);
  protected readonly timetableLabels: Record<TimetableStatus, string> = {
    NoOverlap: 'No overlap',
    Overlaps: 'Overlaps',
    Unknown: 'Unknown',
  };

  // Calendar of the overlaps: one group at a time, one week at a time (only weeks that contain an overlap).
  protected readonly shownGroup = signal<'target' | 'current'>('target');
  private readonly weekIndex = signal(0);

  protected readonly shownGroupTimetable = computed(() => {
    const result = this.timetable();
    return result === null ? null : result[this.shownGroup()];
  });

  protected readonly overlapWeeks = computed(() => {
    const overlaps = this.shownGroupTimetable()?.check.overlaps ?? [];
    return [...new Set(overlaps.map((overlap) => mondayKey(overlap.groupStart)))].sort();
  });

  protected readonly shownWeekIndex = computed(() =>
    Math.min(this.weekIndex(), Math.max(this.overlapWeeks().length - 1, 0)),
  );

  protected readonly shownWeekStart = computed(() => this.overlapWeeks()[this.shownWeekIndex()] ?? null);

  // Both sides of every overlap are drawn as sessions in conflict, so they show up in red side by side.
  protected readonly weekSessions = computed<ScheduledSession[]>(() => {
    const group = this.shownGroupTimetable();
    const weekStart = this.shownWeekStart();
    if (group === null || weekStart === null) {
      return [];
    }

    const sessions = new Map<string, ScheduledSession>();
    const add = (title: string, start: string, end: string, label: string): void => {
      const key = `${title}|${start}|${end}`;
      if (!sessions.has(key)) {
        sessions.set(key, toConflictSession(sessions.size, title, start, end, label));
      }
    };

    for (const overlap of group.check.overlaps) {
      if (mondayKey(overlap.groupStart) !== weekStart) {
        continue;
      }
      add(overlap.groupActivity, overlap.groupStart, overlap.groupEnd, `Group ${group.groupName}`);
      add(overlap.otherActivity, overlap.otherStart, overlap.otherEnd, overlap.otherBlockName);
    }

    return [...sessions.values()];
  });

  protected selectGroup(group: 'target' | 'current'): void {
    this.shownGroup.set(group);
    this.weekIndex.set(0);
  }

  protected moveWeek(step: number): void {
    const last = Math.max(this.overlapWeeks().length - 1, 0);
    this.weekIndex.set(Math.min(Math.max(this.shownWeekIndex() + step, 0), last));
  }

  // Plain comparison of the validated counts; it informs the coordinator and never decides.
  protected timetableComparison(result: RequestTimetableDto): string {
    return compareTimetable(result).text;
  }

  // One button: the timetable check and the AI analysis start together and fail separately.
  protected analyze(): void {
    const current = this.request();
    if (current === null || this.isAnalyzing()) {
      return;
    }

    this.checkTimetable(current.id);
    this.analyzeReason(current.id);
    this.searchSolutions(current.id);
  }

  private checkTimetable(id: number): void {
    this.timetableError.set(null);

    this.changeRequestsService.checkTimetable(id).subscribe({
      next: (result) => this.timetable.set(result),
      error: (error: HttpErrorResponse) => {
        this.timetable.set(null);
        this.timetableError.set(typeof error.error?.title === 'string' ? error.error.title : 'The timetable check failed.');
      },
    });
  }

  private analyzeReason(id: number): void {
    this.isAnalyzing.set(true);
    this.analysisError.set(null);

    this.changeRequestsService.analyze(id).subscribe({
      next: (analysis) => {
        this.analysis.set(analysis);
        this.isAnalyzing.set(false);
      },
      error: (error: HttpErrorResponse) => {
        // The API explains the refusal in the title of its ProblemDetails.
        this.analysisError.set(typeof error.error?.title === 'string' ? error.error.title : 'The AI analysis failed.');
        this.isAnalyzing.set(false);
      },
    });
  }

  private searchSolutions(id: number): void {
    this.isSearchingSolutions.set(true);
    this.solutionsError.set(null);

    this.changeRequestsService.getSolutions(id).subscribe({
      next: (result) => {
        this.solutions.set(result);
        this.isSearchingSolutions.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.solutions.set(null);
        this.solutionsError.set(typeof error.error?.title === 'string' ? error.error.title : 'The solution search failed.');
        this.isSearchingSolutions.set(false);
      },
    });
  }

  protected decide(decision: Decision): void {
    const current = this.request();
    if (current === null || this.isSaving()) {
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set(null);

    const call = decision === 'approve' ? this.store.approve(current.id) : this.store.reject(current.id);
    call.subscribe({
      next: () => {
        this.isSaving.set(false);
        this.router.navigate([this.paths.requests], { state: { message: DECISION_MESSAGES[decision] } });
      },
      error: (error: HttpErrorResponse) => {
        this.isSaving.set(false);
        this.errorMessage.set(this.describe(error));
      },
    });
  }

  // The backend revalidates the request (status, capacity, timetable) and explains a refusal.
  private describe(error: HttpErrorResponse): string {
    const detail = typeof error.error?.detail === 'string' ? error.error.detail : null;

    if (error.status === 0) {
      return 'API unreachable: the decision was not saved.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can handle a request.';
    }
    return detail ?? 'The decision was refused by the server. Refresh the list of requests.';
  }
}
