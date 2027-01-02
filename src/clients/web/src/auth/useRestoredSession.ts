import { useEffect, useState, useSyncExternalStore } from "react";
import { hasSession, readAccessToken, readRole, restoreSession, subscribeSession } from "./session";

export function useRestoredSession(): { ready: boolean; token: string | null; role: string | null } {
  const token = useSyncExternalStore(subscribeSession, readAccessToken, readAccessToken);
  const present = useSyncExternalStore(subscribeSession, hasSession, hasSession);
  const [ready, setReady] = useState(token !== null);

  useEffect(() => {
    let active = true;
    if (token !== null) {
      setReady(true);
      return;
    }

    setReady(false);
    void restoreSession()
      .catch(() => false)
      .then(() => {
        if (active) {
          setReady(true);
        }
      });
    return () => {
      active = false;
    };
  }, [token, present]);

  return { ready, token: readAccessToken(), role: readRole() };
}
