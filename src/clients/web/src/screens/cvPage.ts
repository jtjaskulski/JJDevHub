type CvPage = {
  profile: unknown;
  positions: readonly unknown[];
  projects: readonly unknown[];
  educations: readonly unknown[];
  activities: readonly unknown[];
  languages: readonly unknown[];
  skills: readonly unknown[];
};

export function cvIsEmpty(page: CvPage): boolean {
  return page.profile === null
    && page.positions.length === 0
    && page.projects.length === 0
    && page.educations.length === 0
    && page.activities.length === 0
    && page.languages.length === 0
    && page.skills.length === 0;
}
