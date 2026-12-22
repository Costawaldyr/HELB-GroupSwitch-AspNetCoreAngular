import { RequestTimetableDto } from './change-requests.service';

export type TimetableVerdict = 'Better' | 'Same' | 'Worse' | 'NoOverlap' | 'Unknown';

export interface TimetableComparison {
  readonly verdict: TimetableVerdict;
  readonly text: string;
}

// Plain comparison of the validated overlap counts. It informs the coordinator and never decides.
export function compareTimetable(result: RequestTimetableDto): TimetableComparison {
  const current = result.current.check;
  const target = result.target.check;

  if (current.status === 'Unknown' || target.status === 'Unknown') {
    return {
      verdict: 'Unknown',
      text: 'Coverage is missing for at least one group, so the result is unknown (not conflict-free).',
    };
  }
  if (target.overlapCount === 0) {
    return { verdict: 'NoOverlap', text: 'The requested group has no overlap with the student’s other blocks.' };
  }
  if (target.overlapCount > current.overlapCount) {
    return {
      verdict: 'Worse',
      text: `The requested group has more overlaps (${target.overlapCount}) than the current one (${current.overlapCount}): the change makes the timetable worse.`,
    };
  }
  if (target.overlapCount < current.overlapCount) {
    return {
      verdict: 'Better',
      text: `The requested group has fewer overlaps (${target.overlapCount}) than the current one (${current.overlapCount}).`,
    };
  }
  return {
    verdict: 'Same',
    text: `Both groups have the same number of overlaps (${target.overlapCount}): the change does not improve the timetable.`,
  };
}
