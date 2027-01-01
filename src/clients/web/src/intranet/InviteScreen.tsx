import { useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type IssuedInvite = {
  code: string;
  expiresAt: string;
};

export function InviteScreen() {
  const locale = usePageLocale();
  const client = useApiClient();
  const [invite, setInvite] = useState<IssuedInvite | null>(null);
  const [failed, setFailed] = useState(false);
  const [saving, setSaving] = useState(false);

  async function issue() {
    setSaving(true);
    setFailed(false);
    const result = await client.identity.POST("/identity/invites");
    const next = await readInvite(result.response);
    setSaving(false);
    if (next === null) {
      setFailed(true);
      return;
    }

    setInvite(next);
  }

  return (
    <section className="editor-card">
      <h1>{translate(locale, "intranet.invites")}</h1>
      <button type="button" onClick={() => void issue()} disabled={saving}>
        {translate(locale, "invite.issue")}
      </button>
      {invite === null ? null : (
        <dl className="invite-result">
          <dt>{translate(locale, "invite.code")}</dt>
          <dd className="mono">{invite.code}</dd>
          <dt>{translate(locale, "invite.expires")}</dt>
          <dd>{invite.expiresAt}</dd>
        </dl>
      )}
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </section>
  );
}

async function readInvite(response: Response): Promise<IssuedInvite | null> {
  if (response.status !== 201 && response.status !== 200) {
    return null;
  }

  const payload: unknown = await response.json();
  if (!isRecord(payload)) {
    return null;
  }

  const code = payload.code;
  const expiresAt = payload.expiresAt;
  if (typeof code !== "string" || code.length === 0 || typeof expiresAt !== "string" || expiresAt.length === 0) {
    return null;
  }

  return { code, expiresAt };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
