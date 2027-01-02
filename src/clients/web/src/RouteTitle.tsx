import { useEffect } from "react";
import { useParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { Rise } from "./Rise";

export function RouteTitle({ titleKey }: { titleKey: string }) {
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const title = translate(locale, titleKey);

  useEffect(() => {
    document.title = `${title} · ${translate(locale, "meta.title")}`;
  }, [title, locale]);

  return (
    <Rise when="mount">
      <h1>{title}</h1>
    </Rise>
  );
}
