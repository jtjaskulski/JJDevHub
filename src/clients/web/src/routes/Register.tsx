import { type FormEvent, useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { usePolledQuery } from "@jjdevhub/api-client/query";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";

const openStates = ["Started", "WaitingForLearning"];

const failedStates = ["Rejected", "TimedOut", "Compensated"];

type ApiClient = ReturnType<typeof useApiClient>;

function isOpen(state: string | undefined): boolean {
  return state === undefined || openStates.includes(state);
}

function isFailure(state: string): boolean {
  return failedStates.includes(state);
}

async function readRegistrationState(client: ApiClient, id: string): Promise<string> {
  const result = await client.identity.GET("/identity/registrations/{id}", {
    params: { path: { id } },
  });
  const state = result.data?.state;
  if (typeof state !== "string" || state.length === 0) {
    throw new Error("Brak stanu rejestracji");
  }

  return state;
}

export function Register() {
  const client = useApiClient();
  const navigate = useNavigate();
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [registrationId, setRegistrationId] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);
  const status = usePolledQuery(
    ["identity", "registration", registrationId],
    registrationId !== null,
    () => {
      if (registrationId === null) {
        throw new Error("Brak identyfikatora rejestracji");
      }

      return readRegistrationState(client, registrationId);
    },
    (state, failed) => {
      if (failed) {
        return false;
      }

      return isOpen(state) ? 1000 : false;
    },
  );

  useEffect(() => {
    if (status.data !== "Completed") {
      return;
    }

    navigate("/login");
  }, [status.data, navigate]);

  let message = "";
  if (failed || status.isError || (typeof status.data === "string" && isFailure(status.data))) {
    message = translate(locale, "auth.registerFailed");
  } else if (status.data === "Completed") {
    message = translate(locale, "auth.registerReady");
  } else if (registrationId !== null) {
    message = translate(locale, "auth.registerPending");
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const body = { email, password, code };
    setPassword("");
    setFailed(false);
    try {
      const result = await client.identity.POST("/identity/register", { body });
      const id = result.data?.registrationId;
      if (result.response.status !== 202 || typeof id !== "string" || id.length === 0) {
        setFailed(true);
        return;
      }

      setRegistrationId(id);
    } catch (error) {
      if (error instanceof TypeError) {
        setFailed(true);
        return;
      }

      throw error;
    }
  }

  const form =
    registrationId === null ? (
      <form className="flex flex-col gap-lg" method="post" onSubmit={(event) => void onSubmit(event)}>
        <label className="flex flex-col gap-sm" htmlFor="register-email">
          {translate(locale, "auth.email")}
          <input
            id="register-email"
            name="email"
            type="email"
            autoComplete="email"
            required
            value={email}
            onChange={(event) => setEmail(event.target.value)}
          />
        </label>
        <label className="flex flex-col gap-sm" htmlFor="register-password">
          {translate(locale, "auth.password")}
          <input
            id="register-password"
            name="password"
            type="password"
            autoComplete="new-password"
            required
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />
        </label>
        <label className="flex flex-col gap-sm" htmlFor="register-invite">
          {translate(locale, "auth.invite")}
          <input
            id="register-invite"
            name="code"
            type="text"
            autoComplete="off"
            required
            value={code}
            onChange={(event) => setCode(event.target.value)}
          />
        </label>
        <button type="submit">{translate(locale, "auth.submitRegister")}</button>
      </form>
    ) : null;

  return (
    <section className="flex flex-col gap-lg">
      <h1>{translate(locale, "nav.register")}</h1>
      {form}
      {message.length > 0 ? <p>{message}</p> : null}
    </section>
  );
}
