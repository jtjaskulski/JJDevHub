import { expect, it } from "vitest";
import { latestFirst, parseEntry, parseProfile, periodText } from "./cvEntry";

it("entry_reads_the_whole_convention", () => {
  const entry = parseEntry(
    "Programista | Firma – Klient | 2020-01 – 2025-10\nAplikacje dla banku.\n- SQL Server\n• Code review\nhttps://example.com/a",
  );
  expect(entry).toEqual({
    title: "Programista",
    place: "Firma – Klient",
    period: { from: { year: 2020, month: 1 }, until: { year: 2025, month: 10 } },
    summary: ["Aplikacje dla banku."],
    points: ["SQL Server", "Code review"],
    links: ["https://example.com/a"],
  });
});

it("entry_without_the_convention_is_a_title", () => {
  const entry = parseEntry("Platforma kursów");
  expect(entry.title).toBe("Platforma kursów");
  expect(entry.place).toBe("");
  expect(entry.period).toBeNull();
});

it("entry_keeps_a_place_when_there_is_no_period", () => {
  expect(parseEntry("Angielski | B2+")).toMatchObject({ title: "Angielski", place: "B2+", period: null });
});

it("period_text_covers_ongoing_years_and_single_dates", () => {
  const text = (line: string) => {
    const period = parseEntry(`A | B | ${line}`).period;
    return period === null ? "" : periodText(period, "en", "present");
  };
  expect(text("2021-10 – obecnie")).toBe("Oct 2021 – present");
  expect(text("2021-10 –")).toBe("Oct 2021 – present");
  expect(text("2012 - 2016")).toBe("2012 – 2016");
  expect(text("2012-2016")).toBe("2012 – 2016");
  expect(text("2026")).toBe("2026");
});

it("latest_first_sorts_by_start_and_puts_undated_last", () => {
  const items = ["A | x | 2016-05 – 2019-11", "B", "C | x | 2021-10 – obecnie", "D | x | 2026-05 – 2026-10"].map((text) => ({
    entry: parseEntry(text),
  }));
  expect(latestFirst(items).map((item) => item.entry.title)).toEqual(["D", "C", "A", "B"]);
});

it("profile_reads_name_role_lead_and_summary", () => {
  expect(parseProfile("Ada\nDeveloper\nBuduję.\n\nPierwszy.\nDrugi.")).toEqual({
    name: "Ada",
    role: "Developer",
    lead: "Buduję.",
    summary: ["Pierwszy.", "Drugi."],
  });
});
