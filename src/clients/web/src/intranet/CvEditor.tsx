import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";
import { CvSection } from "./CvSection";

export function CvEditor() {
  const locale = usePageLocale();
  const client = useApiClient();
  const invalidate = useInvalidateKey();
  const query = useReadQuery(["intranet", "cv"], async () => readResult(await client.cv.GET("/cv/manage")));

  if (query.isPending) {
    return <h1>{translate(locale, "nav.cv")}</h1>;
  }

  if (query.isError || query.data === undefined) {
    return (
      <>
        <h1>{translate(locale, "nav.cv")}</h1>
        <p>{translate(locale, "error.load")}</p>
      </>
    );
  }

  const page = query.data;
  const empty = page.profile === null
    && page.positions.length === 0
    && page.projects.length === 0
    && page.educations.length === 0
    && page.activities.length === 0
    && page.languages.length === 0
    && page.skills.length === 0;

  async function reload() {
    invalidate(["intranet", "cv"]);
  }

  return (
    <>
      <h1>{translate(locale, "nav.cv")}</h1>
      {empty ? <p>{translate(locale, "empty.list")}</p> : null}
      {page.profile === null ? null : (
        <CvSection
          label={page.profile.headlinePl}
          text={page.profile.headlinePl}
          version={page.profile.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const profile = page.profile;
            if (profile === null) {
              return new Response(null, { status: 500 });
            }

            const result = await client.cv.PUT("/cv/profiles/{id}", {
              params: { path: { id: profile.id } },
              headers: { "If-Match": etag },
              body: { headlinePl: text, headlineEn: profile.headlineEn, hidden: profile.hidden },
            });
            return result.response;
          }}
        />
      )}
      {page.positions.map((section) => (
        <CvSection
          key={section.id}
          label={section.textPl}
          text={section.textPl}
          version={section.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/positions/{id}", {
              params: { path: { id: section.id } },
              headers: { "If-Match": etag },
              body: { textPl: text, textEn: section.textEn, hidden: section.hidden },
            });
            return result.response;
          }}
        />
      ))}
      {page.projects.map((section) => (
        <CvSection
          key={section.id}
          label={section.textPl}
          text={section.textPl}
          version={section.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/projects/{id}", {
              params: { path: { id: section.id } },
              headers: { "If-Match": etag },
              body: {
                textPl: text,
                textEn: section.textEn,
                technologySlugs: section.technologySlugs,
                hidden: section.hidden,
              },
            });
            return result.response;
          }}
        />
      ))}
      {page.educations.map((section) => (
        <CvSection
          key={section.id}
          label={section.textPl}
          text={section.textPl}
          version={section.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/educations/{id}", {
              params: { path: { id: section.id } },
              headers: { "If-Match": etag },
              body: { textPl: text, textEn: section.textEn, hidden: section.hidden },
            });
            return result.response;
          }}
        />
      ))}
      {page.activities.map((section) => (
        <CvSection
          key={section.id}
          label={section.textPl}
          text={section.textPl}
          version={section.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/activities/{id}", {
              params: { path: { id: section.id } },
              headers: { "If-Match": etag },
              body: { textPl: text, textEn: section.textEn, hidden: section.hidden },
            });
            return result.response;
          }}
        />
      ))}
      {page.languages.map((section) => (
        <CvSection
          key={section.id}
          label={section.textPl}
          text={section.textPl}
          version={section.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/languages/{id}", {
              params: { path: { id: section.id } },
              headers: { "If-Match": etag },
              body: { textPl: text, textEn: section.textEn, hidden: section.hidden },
            });
            return result.response;
          }}
        />
      ))}
      {page.skills.map((skill) => (
        <CvSection
          key={skill.id}
          label={skill.technologySlug}
          text={skill.level}
          version={skill.version}
          onReload={reload}
          onSave={async (text, etag) => {
            const result = await client.cv.PUT("/cv/skills/{id}", {
              params: { path: { id: skill.id } },
              headers: { "If-Match": etag },
              body: { technologySlug: skill.technologySlug, level: text, hidden: skill.hidden },
            });
            return result.response;
          }}
        />
      ))}
    </>
  );
}