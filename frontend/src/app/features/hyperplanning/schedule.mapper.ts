import { ScheduleResponse, ScheduleSessionDto, ScheduledSession } from './hyperplanning.models';

const NO_STUDY_BLOCK = 0;
const NO_CONFLICT = false;
const TIME_PAD_LENGTH = 2;
const TIME_PAD_CHARACTER = '0';

function toTimeText(value: string): string {
  const date = new Date(value);
  const hours = String(date.getHours()).padStart(TIME_PAD_LENGTH, TIME_PAD_CHARACTER);
  const minutes = String(date.getMinutes()).padStart(TIME_PAD_LENGTH, TIME_PAD_CHARACTER);

  return `${hours}:${minutes}`;
}

function toScheduledSession(
  session: ScheduleSessionDto,
  index: number,
  groupName: string,
): ScheduledSession {
  return {
    id: index,
    title: session.activity,
    teacher: session.teacher,
    studyBlockNumber: NO_STUDY_BLOCK,
    groupName,
    subGroupName: session.groupName,
    room: session.room,
    dayOfWeek: new Date(session.start).getDay(),
    startTime: toTimeText(session.start),
    endTime: toTimeText(session.end),
    hasConflict: NO_CONFLICT,
  };
}

export function toScheduledSessions(schedule: ScheduleResponse): ScheduledSession[] {
  return schedule.weeks.flatMap((week) =>
    week.sessions.map((session, index) => toScheduledSession(session, index, schedule.groupName)),
  );
}
