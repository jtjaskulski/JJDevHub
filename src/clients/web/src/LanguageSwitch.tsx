import { useLocation, useNavigate, useParams } from "react-router";
import { translate } from "@jjdevhub/i18n/translate";
import { type Locale } from "@jjdevhub/i18n/locale";

function switchedPath(pathname: string, next: Locale): string {
  const rest = pathname.replace(/^\/(?:pl|en)(?=\/|$)/, "");
  return `/${next}${rest}`;
}

export function LanguageSwitch() {
  const { lang } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  if (lang !== "pl" && lang !== "en") {
    return null;
  }

  const next: Locale = lang === "pl" ? "en" : "pl";
  const labelKey = next === "pl" ? "lang.pl" : "lang.en";

  return (
    <button
      type="button"
      className="tool-button"
      aria-label={translate(next, labelKey)}
      onClick={() => {
        const target = switchedPath(location.pathname, next);
        navigate(`${target}${location.search}${location.hash}`);
      }}
    >
      {next.toUpperCase()}
    </button>
  );
}
