import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { HomeContactCta } from "../HomeContactCta";
import { HomeCourses } from "../HomeCourses";
import { HomeHero } from "../HomeHero";
import { HomeNotes } from "../HomeNotes";
import { HomeProjects } from "../HomeProjects";
import { HomeSkills } from "../HomeSkills";
import { localized } from "../localized";
import { readResult } from "../readResult";
import { usePageLocale } from "./ReadState";

const homeNoteCount = 3;
const homeCourseCount = 3;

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

  const headline = cv.data === undefined || cv.data.profile === null
    ? ""
    : localized(locale, cv.data.profile.headlinePl, cv.data.profile.headlineEn);
  const projects = cv.data === undefined
    ? []
    : cv.data.projects.map((item) => ({
      id: item.id,
      text: localized(locale, item.textPl, item.textEn),
      slugs: item.technologySlugs,
    }));
  const skills = cv.data === undefined
    ? []
    : cv.data.skills.map((skill) => {
      const name = localized(locale, skill.namePl, skill.nameEn);
      const label = skill.catalogMissing || name.length === 0 ? skill.technologySlug : name;
      return { id: skill.id, slug: skill.technologySlug, label };
    });
  const articles = notes.data === undefined ? [] : notes.data.slice(0, homeNoteCount);
  const courseItems = courses.data === undefined ? [] : courses.data.slice(0, homeCourseCount);

  return (
    <>
      <HomeHero locale={locale} localePath={localePath} headline={headline} />
      <HomeProjects locale={locale} items={projects} />
      <HomeSkills locale={locale} localePath={localePath} items={skills} />
      <HomeNotes locale={locale} localePath={localePath} items={articles} />
      <HomeCourses locale={locale} localePath={localePath} items={courseItems} />
      <HomeContactCta locale={locale} localePath={localePath} />
    </>
  );
}
