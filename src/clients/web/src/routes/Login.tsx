import { type FormEvent } from "react";
import { useParams, useSearchParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { beginLogin } from "../auth/session";

export function Login() {
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const [params] = useSearchParams();
  const next = params.get("next");

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const url = await beginLogin(next);
    window.location.assign(url);
  }

  return (
    <form className="flex flex-col gap-lg" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h1>{translate(locale, "nav.login")}</h1>
      <button type="submit">{translate(locale, "auth.submitLogin")}</button>
    </form>
  );
}
