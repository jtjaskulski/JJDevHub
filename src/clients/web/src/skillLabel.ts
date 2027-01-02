import { type Locale } from "@jjdevhub/i18n/locale";
import { localized } from "./localized";

type Skill = { technologySlug: string; namePl: string; nameEn: string; catalogMissing: boolean };

export function skillLabel(locale: Locale, skill: Skill): string {
  const name = localized(locale, skill.namePl, skill.nameEn);
  return skill.catalogMissing || name.length === 0 ? skill.technologySlug : name;
}

export function technologyLabels(locale: Locale, skills: Skill[], slugs: string[]): string[] {
  return slugs.map((slug) => {
    const skill = skills.find((item) => item.technologySlug === slug);
    return skill === undefined ? slug : skillLabel(locale, skill);
  });
}
