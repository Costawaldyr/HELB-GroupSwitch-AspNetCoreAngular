const DAYS_PER_WEEK = 7;
const THURSDAY_OFFSET = 3;
const FRIDAY_OFFSET = 4;
const MILLISECONDS_PER_DAY = 24 * 60 * 60 * 1000;
const SHORT_DATE_FORMAT = new Intl.DateTimeFormat('en-GB', { day: '2-digit', month: 'short' });

export function mondayOf(date: Date): Date {
  const daysSinceMonday = (date.getDay() + DAYS_PER_WEEK - 1) % DAYS_PER_WEEK;
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() - daysSinceMonday);
}

export function addWeeks(monday: Date, weeks: number): Date {
  return new Date(
    monday.getFullYear(),
    monday.getMonth(),
    monday.getDate() + weeks * DAYS_PER_WEEK,
  );
}

export function isoWeekNumber(monday: Date): number {
  const thursday = Date.UTC(
    monday.getFullYear(),
    monday.getMonth(),
    monday.getDate() + THURSDAY_OFFSET,
  );
  const thursdayDate = new Date(thursday);
  const yearStart = Date.UTC(thursdayDate.getUTCFullYear(), 0, 1);
  const dayOfYear = (thursday - yearStart) / MILLISECONDS_PER_DAY + 1;

  return Math.ceil(dayOfYear / DAYS_PER_WEEK);
}

export function formatWeekRange(monday: Date): string {
  const friday = new Date(
    monday.getFullYear(),
    monday.getMonth(),
    monday.getDate() + FRIDAY_OFFSET,
  );

  return `${SHORT_DATE_FORMAT.format(monday)} – ${SHORT_DATE_FORMAT.format(friday)} ${friday.getFullYear()}`;
}
