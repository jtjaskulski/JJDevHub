import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { useVersions, type VersionField, versionFields } from "./useVersions";
import { webVersion } from "./webVersion";

export function Footer({ locale }: { locale: Locale }) {
  const versions = useVersions();
  return (
    <footer className="flex flex-col gap-sm px-lg py-md">
      <span>
        {translate(locale, "footer.versionLabel")}
        {" "}
        {webVersion()}
      </span>
      <ul>
        {versionFields.map((field) => (
          <li key={field}>
            <span>{translate(locale, `version.${field}`)}</span>
            {" "}
            <span>{versionText(versions.data, versions.isError, field, translate(locale, "version.missing"))}</span>
          </li>
        ))}
      </ul>
    </footer>
  );
}

function versionText(
  report: { [Key in VersionField]: string } | undefined,
  failed: boolean,
  field: VersionField,
  missing: string,
): string {
  if (failed || report === undefined) {
    return missing;
  }

  const value = report[field];
  if (typeof value !== "string" || value.length === 0) {
    return missing;
  }

  return value;
}
