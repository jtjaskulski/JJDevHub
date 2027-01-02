import { type FormEvent, useState } from "react";
import { Link, useParams, useSearchParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { authorizeReturnUrl, beginLogin, localAuthorizeReturn, postAccountLogin } from "../auth/session";

export function Login() {
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const [params] = useSearchParams();
  const next = params.get("next");
  const failed = params.get("failed") === "1";
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const existing = localAuthorizeReturn(params.get("returnUrl"));
    const returnUrl = existing ?? authorizeReturnUrl(await beginLogin(next));
    const secret = password;
    setPassword("");
    postAccountLogin(email, secret, returnUrl);
  }

  return (
    <form className="auth-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h1>{translate(locale, "nav.login")}</h1>
      <p className="muted">{translate(locale, "auth.lead")}</p>
      {failed ? <p>{translate(locale, "auth.error")}</p> : null}
      <label htmlFor="login-email">
        {translate(locale, "auth.email")}
        <input
          id="login-email"
          name="email"
          type="email"
          autoComplete="username"
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
        />
      </label>
      <label htmlFor="login-password">
        {translate(locale, "auth.password")}
        <input
          id="login-password"
          name="password"
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(event) => setPassword(event.target.value)}
        />
      </label>
      <button type="submit">{translate(locale, "auth.submitLogin")}</button>
      <Link to="/register">{translate(locale, "nav.register")}</Link>
    </form>
  );
}
