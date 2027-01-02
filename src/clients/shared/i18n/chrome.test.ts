// @vitest-environment node

import { expect, it } from "vitest";
import en from "./en.json" with { type: "json" };
import pl from "./pl.json" with { type: "json" };

const dictionary = [
  "nav.home",
  "nav.cv",
  "nav.courses",
  "nav.notes",
  "nav.contact",
  "nav.menu",
  "footer.links",
  "nav.login",
  "nav.register",
  "nav.logout",
  "nav.intranet",
  "nav.about",
  "lang.pl",
  "lang.en",
  "footer.versionLabel",
  "version.identity",
  "version.news",
  "version.learning",
  "version.cv",
  "version.contact",
  "version.gateway",
  "version.missing",
  "auth.email",
  "auth.password",
  "auth.invite",
  "auth.submitLogin",
  "auth.submitRegister",
  "auth.error",
  "auth.lead",
  "auth.callbackPending",
  "state.loading",
  "auth.registerPending",
  "auth.registerReady",
  "auth.registerFailed",
  "contact.name",
  "contact.email",
  "contact.message",
  "contact.submit",
  "contact.recruiter.title",
  "contact.recruiter.success",
  "contact.recruiter.lead",
  "contact.failed",
  "contact.student.title",
  "contact.student.success",
  "contact.student.forbidden",
  "inbox.students.title",
  "inbox.recruiters.title",
  "inbox.empty",
  "inbox.email",
  "inbox.topic",
  "inbox.when",
  "inbox.from",
  "intranet.catalog",
  "intranet.invites",
  "invite.issue",
  "invite.code",
  "invite.expires",
  "cv.profile",
  "cv.positions",
  "cv.projects",
  "cv.educations",
  "cv.activities",
  "cv.languages",
  "cv.skills",
  "cv.now",
  "cv.print",
  "cv.entryHint",
  "cv.profileHint",
  "about.title",
  "empty.list",
  "error.load",
  "error.notFound",
  "visibility.public",
  "visibility.students",
  "visibility.private",
  "editor.save",
  "editor.create",
  "editor.new",
  "editor.conflict",
  "editor.reload",
  "editor.slug",
  "editor.titlePl",
  "editor.titleEn",
  "editor.bodyEn",
  "editor.headlinePl",
  "editor.headlineEn",
  "editor.textEn",
  "editor.hidden",
  "editor.visibility",
  "editor.publish",
  "editor.remove",
  "editor.level",
  "editor.technology",
  "editor.category",
  "editor.order",
  "editor.saved",
  "lesson.complete",
  "brand.name",
  "skip.content",
  "theme.day",
  "theme.night",
  "home.kicker",
  "home.heroFallback",
  "home.lead",
  "home.ctaCv",
  "home.ctaContact",
  "home.projects",
  "home.experience",
  "home.moreExperience",
  "home.skills",
  "home.notes",
  "home.courses",
  "home.moreNotes",
  "home.moreCourses",
  "home.contactTitle",
  "home.contactLead",
  "meta.description",
  "meta.title",
] as const;

function sortedKeys(catalog: object): string[] {
  return Object.keys(catalog).sort();
}

function assertSentences(catalog: Record<string, unknown>) {
  for (const value of Object.values(catalog)) {
    expect(typeof value).toBe("string");
    if (typeof value !== "string") {
      continue;
    }
    expect(value.length).toBeGreaterThan(0);
    expect(value).toBe(value.trim());
    expect(value.includes("{")).toBe(false);
  }
}

it("chrome_keys_match_in_both_locales", () => {
  expect(sortedKeys(pl)).toEqual(sortedKeys(en));
});

it("chrome_keys_equal_the_dictionary", () => {
  expect(sortedKeys(pl)).toEqual([...dictionary].sort());
});

it("chrome_values_are_sentences", () => {
  assertSentences(pl);
  assertSentences(en);
  expect(pl).not.toEqual(en);
});
