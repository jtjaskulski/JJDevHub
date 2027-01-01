import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "./ReadState";

export function LoadingState() {
  const locale = usePageLocale();
  return <p className="state-loading">{translate(locale, "state.loading")}</p>;
}
