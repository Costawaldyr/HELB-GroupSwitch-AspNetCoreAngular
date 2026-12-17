export interface ScheduledSession {
  id: number;
  title: string;
  teacher: string;
  studyBlockNumber: number;
  groupName: string;
  room: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  hasConflict: boolean;
}

export interface ScheduleQuery {
  readonly group: string;
  readonly firstWeek: number;
  readonly lastWeek: number;
}

export interface ScheduleSessionDto {
  readonly activity: string;
  readonly start: string;
  readonly end: string;
  readonly room: string;
  readonly teacher: string;
  readonly remark: string;
  readonly isCancelled: boolean;
}

export interface WeekScheduleDto {
  readonly week: number;
  readonly coverage: string;
  readonly lastVerifiedAtUtc: string | null;
  readonly sessions: readonly ScheduleSessionDto[];
}

export interface ScheduleResponse {
  readonly groupName: string;
  readonly academicYear: string;
  readonly weeks: readonly WeekScheduleDto[];
}

export type ImportStatus =
  'Running' | 'Finished' | 'Failed' | 'PartiallyCompleted' | 'Cancelled' | 'Interrupted';

export interface ImportRunDto {
  readonly id: number;
  readonly startedAt: string;
  readonly finishedAt: string | null;
  readonly status: ImportStatus;
  readonly groupsImported: number;
  readonly sessionsImported: number;
  readonly requestedGroupName: string | null;
  readonly academicYear: string | null;
  readonly firstWeek: number | null;
  readonly lastWeek: number | null;
  readonly successfulWeeks: number;
  readonly rejectedWeeks: number;
  readonly cancellationRequested: boolean;
}

export interface ImportLogDto {
  readonly moment: string;
  readonly level: string;
  readonly message: string;
}

export interface ImportDetailsDto {
  readonly run: ImportRunDto;
  readonly log: readonly ImportLogDto[];
}
