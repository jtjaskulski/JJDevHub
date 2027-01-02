export type CvMonth = { year: number; month: number | null };

export type CvPeriod = { from: CvMonth; until: CvMonth | null };

export type CvEntry = {
  title: string;
  place: string;
  period: CvPeriod | null;
  summary: string[];
  points: string[];
  links: string[];
};

export type CvProfile = { name: string; role: string; lead: string; summary: string[] };

const periodPattern = /^(\d{4})(?:-(\d{2}))?(?:\s*[–-]\s*(.*))?$/;
const monthPattern = /^(\d{4})(?:-(\d{2}))?$/;
const pointPattern = /^[-•]\s+/;

export function parseEntry(text: string): CvEntry {
  const [head = "", ...rest] = textLines(text);
  const cells = head.split("|").map((cell) => cell.trim());
  const period = cells.length > 1 ? parsePeriod(cells.at(-1) ?? "") : null;
  const named = period === null ? cells : cells.slice(0, -1);
  const links = rest.filter((line) => line.startsWith("https://"));
  const points = rest.filter((line) => pointPattern.test(line));
  return {
    title: named[0] ?? "",
    place: named.slice(1).join(", "),
    period,
    summary: rest.filter((line) => !links.includes(line) && !points.includes(line)),
    points: points.map((line) => line.replace(pointPattern, "")),
    links,
  };
}

export function parseProfile(text: string): CvProfile {
  const [name = "", role = "", lead = "", ...summary] = textLines(text);
  return { name, role, lead, summary };
}

export function latestFirst<T extends { entry: CvEntry }>(items: T[]): T[] {
  return [...items].sort((left, right) => compare(right.entry.period, left.entry.period));
}

export function periodText(period: CvPeriod, locale: string, now: string): string {
  const from = monthText(period.from, locale);
  if (period.until === null) {
    return `${from} – ${now}`;
  }

  const until = monthText(period.until, locale);
  return from === until ? from : `${from} – ${until}`;
}

function textLines(text: string): string[] {
  return text.split("\n").map((line) => line.trim()).filter((line) => line.length > 0);
}

function parsePeriod(text: string): CvPeriod | null {
  const match = periodPattern.exec(text);
  if (match === null) {
    return null;
  }

  const from = toMonth(match[1], match[2]);
  const end = match[3];
  if (end === undefined) {
    return { from, until: from };
  }

  const until = monthPattern.exec(end);
  return { from, until: until === null ? null : toMonth(until[1], until[2]) };
}

function toMonth(year: string, month: string | undefined): CvMonth {
  return { year: Number(year), month: month === undefined ? null : Number(month) };
}

function monthText(value: CvMonth, locale: string): string {
  if (value.month === null) {
    return String(value.year);
  }

  const date = new Date(Date.UTC(value.year, value.month - 1, 1));
  return new Intl.DateTimeFormat(locale, { month: "short", year: "numeric", timeZone: "UTC" }).format(date);
}

function compare(left: CvPeriod | null, right: CvPeriod | null): number {
  if (left === null || right === null) {
    return Number(left !== null) - Number(right !== null);
  }

  return rank(left.from) - rank(right.from);
}

function rank(value: CvMonth): number {
  return value.year * 12 + (value.month ?? 12);
}
