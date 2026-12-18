import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";

export function RecruiterInbox() {
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["inbox", "recruiter"], async () => {
    return readResult(await client.contact.GET("/contact/inquiries/recruiters"));
  });
  if (query.isPending) {
    return <h1>{translate(locale, "inbox.recruiters.title")}</h1>;
  }

  if (query.isError || query.data === undefined) {
    return (
      <>
        <h1>{translate(locale, "inbox.recruiters.title")}</h1>
        <p>{translate(locale, "error.load")}</p>
      </>
    );
  }

  const empty = query.data.length === 0 ? <p>{translate(locale, "inbox.empty")}</p> : null;
  return (
    <>
      <h1>{translate(locale, "inbox.recruiters.title")}</h1>
      {empty}
      <ul>
        {query.data.map((item) => (
          <li key={item.id}>{item.message}</li>
        ))}
      </ul>
    </>
  );
}