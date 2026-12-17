import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { webVersion } from "./webVersion";

export function Footer({ locale }: { locale: Locale }) {
  return (
    <footer className="flex gap-sm px-lg py-md">
      <span>{translate(locale, "footer.versionLabel")}</span>
      {" "}
      <span>{webVersion()}</span>
    </footer>
  );
}
