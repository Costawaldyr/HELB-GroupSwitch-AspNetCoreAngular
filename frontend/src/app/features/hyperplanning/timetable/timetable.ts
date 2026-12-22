import { Component, computed, input } from '@angular/core';
import { ScheduledSession } from '../hyperplanning.models';
import {
  DAY_END_MINUTES,
  FIRST_HOUR,
  MINUTES_PER_HOUR,
  PIXELS_PER_MINUTE,
  WORKING_DAYS,
} from './timetable.constants';

interface SessionPlacement {
  readonly session: ScheduledSession;
  readonly top: number;
  readonly height: number;
  // Sessions that overlap in time are drawn side by side: lane / lanes gives the horizontal slot.
  readonly lane: number;
  readonly lanes: number;
}

interface TimeMark {
  readonly label: string;
  readonly top: number;
}

const HALF_HOUR_MINUTES = MINUTES_PER_HOUR / 2;
const COLOR_WHEEL_DEGREES = 360;

function minutesOf(time: string): number {
  const [hours, minutes] = time.split(':').map(Number);
  return hours * MINUTES_PER_HOUR + minutes;
}

function placeSession(session: ScheduledSession): SessionPlacement {
  const startMinutes = minutesOf(session.startTime);
  const endMinutes = minutesOf(session.endTime);
  const dayStartMinutes = FIRST_HOUR * MINUTES_PER_HOUR;

  return {
    session,
    top: (startMinutes - dayStartMinutes) * PIXELS_PER_MINUTE,
    height: (endMinutes - startMinutes) * PIXELS_PER_MINUTE,
    lane: 0,
    lanes: 1,
  };
}

// Groups the sessions of one day into clusters of transitively overlapping sessions and gives each a lane.
function assignLanes(placements: SessionPlacement[]): SessionPlacement[] {
  const sorted = [...placements].sort((a, b) => a.top - b.top || b.height - a.height);
  const result: SessionPlacement[] = [];
  let cluster: SessionPlacement[] = [];
  let laneEnds: number[] = [];
  let clusterEnd = -Infinity;

  const closeCluster = (): void => {
    const lanes = laneEnds.length;
    result.push(...cluster.map((placement) => ({ ...placement, lanes })));
    cluster = [];
    laneEnds = [];
  };

  for (const placement of sorted) {
    if (cluster.length > 0 && placement.top >= clusterEnd) {
      closeCluster();
    }

    let lane = laneEnds.findIndex((end) => end <= placement.top);
    if (lane === -1) {
      lane = laneEnds.length;
      laneEnds.push(0);
    }

    laneEnds[lane] = placement.top + placement.height;
    clusterEnd = cluster.length === 0 ? laneEnds[lane] : Math.max(clusterEnd, laneEnds[lane]);
    cluster.push({ ...placement, lane });
  }

  if (cluster.length > 0) {
    closeCluster();
  }

  return result;
}

function timeMarkOf(minutes: number): TimeMark {
  const hours = String(Math.floor(minutes / MINUTES_PER_HOUR)).padStart(2, '0');
  const remainder = String(minutes % MINUTES_PER_HOUR).padStart(2, '0');

  return {
    label: `${hours}:${remainder}`,
    top: (minutes - FIRST_HOUR * MINUTES_PER_HOUR) * PIXELS_PER_MINUTE,
  };
}

function buildTimeMarks(): TimeMark[] {
  const firstMinute = FIRST_HOUR * MINUTES_PER_HOUR;
  const count = (DAY_END_MINUTES - firstMinute) / HALF_HOUR_MINUTES;

  return Array.from({ length: count + 1 }, (_, index) =>
    timeMarkOf(firstMinute + index * HALF_HOUR_MINUTES),
  );
}

function courseHue(title: string): number {
  let hash = 0;

  for (const character of title.trim().toLocaleLowerCase()) {
    hash = (hash * 31 + character.charCodeAt(0)) >>> 0;
  }

  return hash % COLOR_WHEEL_DEGREES;
}

@Component({
  selector: 'app-timetable',
  templateUrl: './timetable.html',
  styleUrl: './timetable.css',
})
export class Timetable {
  readonly sessions = input<readonly ScheduledSession[]>([]);

  protected readonly days = WORKING_DAYS;
  protected readonly timeMarks = buildTimeMarks();
  protected readonly gridHeight =
    (DAY_END_MINUTES - FIRST_HOUR * MINUTES_PER_HOUR) * PIXELS_PER_MINUTE;
  private readonly placements = computed(() => this.sessions().map(placeSession));

  protected placementsOn(dayOfWeek: number): SessionPlacement[] {
    return assignLanes(this.placements().filter((placement) => placement.session.dayOfWeek === dayOfWeek));
  }

  protected courseHueOf(session: ScheduledSession): number {
    return courseHue(session.title);
  }
}
