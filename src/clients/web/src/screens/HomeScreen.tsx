import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { latestFirst, parseEntry, parseProfile } from "../cvEntry";
import { HomeContactCta } from "../HomeContactCta";
import { HomeCourses } from "../HomeCourses";
import { HomeExperience } from "../HomeExperience";
import { HomeHero } from "../HomeHero";
import { HomeNotes } from "../HomeNotes";
import { HomeProjects } from "../HomeProjects";
import { HomeSkills } from "../HomeSkills";
import { localized } from "../localized";
import { readResult } from "../readResult";
import { skillLabel, technologyLabels } from "../skillLabel";
import { usePageLocale } from "./ReadState";

const homeItemCount = 3;

export function HomeScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const cv = useReadQuery(["home", "cv", locale], async () => readResult(await client.cv.GET("/cv")));
  const notes = useReadQuery(["home", "notes", locale], async () => readResult(await client.news.GET("/news/articles")));
  const courses = useReadQuery(["home", "courses", locale], async () => readResult(await client.learning.GET("/learning/courses")));
  if (cv.isError || notes.isError || courses.isError) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const waiting = cv.isPending || notes.isPending || courses.isPending;
  if (!waiting && (cv.data === undefined || notes.data === undefined || courses.data === undefined)) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const page = cv.data;
  const headline = page?.profile ?? null;
  const profile = parseProfile(headline === null ? "" : localized(locale, headline.headlinePl, headline.headlineEn));
  const skills = page?.skills ?? [];
  const projects = (page?.projects ?? []).map((item) => ({
    id: item.id,
    entry: parseEntry(localized(locale, item.textPl, item.textEn)),
    technologies: technologyLabels(locale, skills, item.technologySlugs),
  }));
  const positions = (page?.positions ?? []).map((item) => ({
    id: item.id,
    entry: parseEntry(localized(locale, item.textPl, item.textEn)),
  }));
  const chips = skills.map((skill) => ({ id: skill.id, slug: skill.technologySlug, label: skillLabel(locale, skill) }));

  return (
    <>
      <HomeHero locale={locale} localePath={localePath} profile={profile} />
      <HomeProjects locale={locale} items={projects} />
      <HomeExperience locale={locale} localePath={localePath} items={latestFirst(positions).slice(0, homeItemCount)} />
      <HomeSkills locale={locale} localePath={localePath} items={chips} />
      <HomeCourses locale={locale} localePath={localePath} items={(courses.data ?? []).slice(0, homeItemCount)} />
      <HomeNotes locale={locale} localePath={localePath} items={(notes.data ?? []).slice(0, homeItemCount)} />
      <HomeContactCta locale={locale} localePath={localePath} />
    </>
  );
}
