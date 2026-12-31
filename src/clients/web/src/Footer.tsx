import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { useVersions, type VersionField, versionFields } from "./useVersions";
import { webVersion } from "./webVersion";

export function Footer({ locale }: { locale: Locale }) {
  const versions = useVersions();
  return (
    <footer className="shell-footer">
      <span className="mono">
        {translate(locale, "footer.versionLabel")}
        {" "}
        {webVersion()}
      </span>
      <ul aria-busy={versions.isPending}>
        {versionFields.map((field) => (
          <li key={field}>
            <span>{translate(locale, `version.${field}`)}</span>
            {" "}
            <span className="mono">
              {versionText(
                versions.data,
                versions.isPending,
                versions.isError,
                field,
                translate(locale, "version.missing"),
              )}
            </span>
          </li>
        ))}
      </ul>
    </footer>
  );
}

function versionText(
  report: { [Key in VersionField]: string } | undefined,
  pending: boolean,
  failed: boolean,
  field: VersionField,
  missing: string,
): string {
  if (pending) {
    return "";
  }

  if (failed || report === undefined) {
    return missing;
  }

  const value = report[field];
  if (typeof value !== "string" || value.length === 0) {
    return missing;
  }

  return value;
}
