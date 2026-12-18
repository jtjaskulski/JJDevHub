import { useEffect, useSyncExternalStore } from "react";
import { useInvalidateKey } from "@jjdevhub/api-client/query";
import { readAccessToken, subscribeSession } from "../auth/session";
import { inboxStreamUrl, inquiryKind } from "./inboxStream";

export function InboxStream() {
  const invalidate = useInvalidateKey();
  const token = useSyncExternalStore(subscribeSession, readAccessToken, readAccessToken);

  useEffect(() => {
    if (token === null || token.length === 0 || typeof EventSource === "undefined") {
      return undefined;
    }

    const source = new EventSource(inboxStreamUrl(token));
    function onInquiry(event: Event) {
      if (!(event instanceof MessageEvent) || typeof event.data !== "string") {
        return;
      }

      const kind = inquiryKind(event.data);
      if (kind === null) {
        return;
      }

      invalidate(["inbox", kind]);
    }

    source.addEventListener("inquiry", onInquiry);
    return () => {
      source.removeEventListener("inquiry", onInquiry);
      source.close();
    };
  }, [invalidate, token]);

  return null;
}