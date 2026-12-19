import { useState } from "react";

export function useSaveWithMatch() {
  const [conflict, setConflict] = useState(false);
  const [failed, setFailed] = useState(false);
  const [saving, setSaving] = useState(false);

  async function save(send: () => Promise<Response>): Promise<Response | null> {
    if (conflict || saving) {
      return null;
    }

    setSaving(true);
    setFailed(false);
    try {
      const response = await send();
      if (response.status === 412 || response.status === 409) {
        setConflict(true);
        return null;
      }

      if (!response.ok) {
        setFailed(true);
        return null;
      }

      return response;
    } finally {
      setSaving(false);
    }
  }

  function clearConflict() {
    setConflict(false);
    setFailed(false);
  }

  return { conflict, failed, saving, save, clearConflict };
}