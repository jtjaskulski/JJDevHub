import { useEffect, useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { completeLogin } from "./session";

export function Callback() {
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const [failed, setFailed] = useState(false);
  const code = params.get("code");
  const state = params.get("state");

  useEffect(() => {
    if (code === null || state === null) {
      setFailed(true);
      return;
    }

    let active = true;
    void completeLogin(code, state).then(
      (result) => {
        if (!active) {
          return;
        }

        if (!result.ok) {
          setFailed(true);
          return;
        }

        navigate(result.next);
      },
      () => {
        if (active) {
          setFailed(true);
        }
      },
    );
    return () => {
      active = false;
    };
  }, [code, state, navigate]);

  if (failed) {
    return (
      <section className="auth-card">
        <h1>{translate(locale, "auth.error")}</h1>
      </section>
    );
  }

  return (
    <section className="auth-card">
      <h1>{translate(locale, "auth.callbackPending")}</h1>
    </section>
  );
}
