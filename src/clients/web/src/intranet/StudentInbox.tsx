import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";

export function StudentInbox() {
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["inbox", "student"], async () => {
    return readResult(await client.contact.GET("/contact/inquiries/students"));
  });
  if (query.isPending) {
    return <LoadingState />;
  }

  if (query.isError || query.data === undefined) {
    return (
      <>
        <h1>{translate(locale, "inbox.students.title")}</h1>
        <p>{translate(locale, "error.load")}</p>
      </>
    );
  }

  const empty = query.data.length === 0 ? <p>{translate(locale, "inbox.empty")}</p> : null;
  return (
    <>
      <h1>{translate(locale, "inbox.students.title")}</h1>
      {empty}
      <ul className="card-grid">
        {query.data.map((item) => (
          <li key={item.id} className="card">
            <p>
              {translate(locale, "inbox.from")} {item.email}
            </p>
            {item.topic === null || item.topic.length === 0 ? null : (
              <p>
                {translate(locale, "inbox.topic")} {item.topic}
              </p>
            )}
            <p>
              {translate(locale, "inbox.when")} {item.occurredAt}
            </p>
            <p>{item.message}</p>
          </li>
        ))}
      </ul>
    </>
  );
}
