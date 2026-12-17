const DAYS_PER_WEEK = 7;
const MILLISECONDS_PER_DAY = 24 * 60 * 60 * 1000;
const FIRST_ACADEMIC_WEEK = 1;
const ACADEMIC_YEAR_FIRST_MONDAY = new Date(2026, 8, 14);

function utcDayOf(date: Date): number {
  return Date.UTC(date.getFullYear(), date.getMonth(), date.getDate());
}

export function academicWeekOf(monday: Date): number {
  const elapsedDays = Math.round(
    (utcDayOf(monday) - utcDayOf(ACADEMIC_YEAR_FIRST_MONDAY)) / MILLISECONDS_PER_DAY,
  );

  return Math.floor(elapsedDays / DAYS_PER_WEEK) + FIRST_ACADEMIC_WEEK;
}
