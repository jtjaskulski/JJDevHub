import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { problemFromBody } from "@jjdevhub/api-client/client";
import { useCommandMutation } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { Rise } from "../Rise";
import { usePageLocale } from "./ReadState";

export function StudentContactScreen() {
  const locale = usePageLocale();
  const client = useApiClient();
  const [message, setMessage] = useState("");
  const mutation = useCommandMutation(["contact", "student"], async (body: { message: string }) => {
    const result = await client.contact.POST("/contact/inquiries/student", {
      params: { header: { "Idempotency-Key": crypto.randomUUID() } },
      body: { message: body.message, topic: null },
    });
    if (!result.response.ok) {
      throw problemFromBody(result.error, result.response.status);
    }
  });

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.mutate({ message });
  }

  const failure = mutation.isError ? <p role="alert">{translate(locale, "contact.failed")}</p> : null;
  const form = mutation.isSuccess ? (
    <p>{translate(locale, "contact.student.success")}</p>
  ) : (
    <form className="contact-form" onSubmit={onSubmit}>
      {failure}
      <label>
        {translate(locale, "contact.message")}
        <textarea name="message" rows={7} maxLength={4000} required value={message} onChange={(event) => setMessage(event.target.value)} />
      </label>
      <button type="submit" disabled={mutation.isPending}>{translate(locale, "contact.submit")}</button>
    </form>
  );

  return (
    <Rise when="mount">
      <h1>{translate(locale, "contact.student.title")}</h1>
      {form}
    </Rise>
  );
}
