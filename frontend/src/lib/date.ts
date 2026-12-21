// The API sends two kinds of dates:
// - calendar dates (due date, validity, expected date, cash-flow day) such as "2027-03-16T00:00:00"
//   or "2026-12-01T00:00:00Z". Only the YYYY-MM-DD part matters; going through `new Date()`
//   would shift them one day back in Brazil (UTC-3).
// - moments (createdAt, changedAt) stored in UTC, sometimes without the "Z" suffix.

const ISO_DATE = /^(\d{4})-(\d{2})-(\d{2})/;

function pad(n: number): string {
  return String(n).padStart(2, '0');
}

/** "2027-03-16T00:00:00" → "16/03/2027". Never shifts by time zone. */
export function formatDateOnly(value: string | null | undefined): string {
  const match = value ? ISO_DATE.exec(value) : null;
  if (!match) return '—';
  const [, year, month, day] = match;
  return `${day}/${month}/${year}`;
}

/** "2026-12-01T00:00:00Z" → "01/12". */
export function formatDayMonth(value: string): string {
  const match = ISO_DATE.exec(value);
  return match ? `${match[3]}/${match[2]}` : '';
}

/** Parses a UTC moment from the API, adding the missing "Z" when the backend omits it. */
export function parseApiTimestamp(value: string): Date {
  const hasZone = /(Z|[+-]\d{2}:?\d{2})$/.test(value);
  return new Date(hasZone ? value : `${value}Z`);
}

/** Local calendar date of a UTC moment from the API, e.g. "16/12/2026". */
export function formatTimestampDate(value: string): string {
  return parseApiTimestamp(value).toLocaleDateString('pt-BR');
}

/** Local date and time of a UTC moment from the API, e.g. "16/12/2026, 20:35". */
export function formatTimestamp(value: string): string {
  return parseApiTimestamp(value).toLocaleString('pt-BR', { dateStyle: 'short', timeStyle: 'short' });
}

/** Local date as the value of an <input type="date"> ("YYYY-MM-DD"). */
export function toDateInputValue(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** Today plus `days`, as an <input type="date"> value. */
export function dateInputFromToday(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return toDateInputValue(date);
}

/** Current local month as "YYYY-MM". */
/** True when a date-only API value ("2026-12-15" or "2026-12-15T00:00:00") is before today. */
export function isBeforeToday(value: string | null | undefined): boolean {
  if (!value) return false;
  return value.slice(0, 10) < toDateInputValue(new Date());
}

/** Due dates the API accepts: from 01/01/2000 up to ten years from today. */
export const DUE_DATE_MIN = '2000-01-01';
export function dueDateMax(): string {
  const limit = new Date();
  limit.setFullYear(limit.getFullYear() + 10);
  return toDateInputValue(limit);
}

export function currentMonthValue(): string {
  const now = new Date();
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}`;
}

/** "YYYY-MM" → first day of that month and first day of the next one, as "YYYY-MM-DD". */
export function monthToDateRange(month: string): { startDate: string; endDate: string } {
  const [year, m] = month.split('-').map(Number);
  const next = m === 12 ? { year: year + 1, month: 1 } : { year, month: m + 1 };
  return {
    startDate: `${year}-${pad(m)}-01`,
    endDate: `${next.year}-${pad(next.month)}-01`,
  };
}
