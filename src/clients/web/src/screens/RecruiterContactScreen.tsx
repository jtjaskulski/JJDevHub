import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { problemFromBody } from "@jjdevhub/api-client/client";
import { useCommandMutation } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { Rise } from "../Rise";
import { usePageLocale } from "./ReadState";

const limits = { name: 200, email: 320, message: 4000 };

export function RecruiterContactScreen() {
  const locale = usePageLocale();
  const client = useApiClient();
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState("");
  const mutation = useCommandMutation(["contact", "recruiter"], async (body: { name: string; email: string; message: string }) => {
    const result = await client.contact.POST("/contact/inquiries/recruiter", {
      params: { header: { "Idempotency-Key": crypto.randomUUID() } },
      body,
    });
    if (!result.response.ok) {
      throw problemFromBody(result.error, result.response.status);
    }
  });

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    mutation.mutate({ name, email, message });
  }

  const failure = mutation.isError ? <p role="alert">{translate(locale, "contact.failed")}</p> : null;
  const form = mutation.isSuccess ? (
    <p role="status" className="card">{translate(locale, "contact.recruiter.success")}</p>
  ) : (
    <form className="contact-form" onSubmit={onSubmit}>
      {failure}
      <label>
        {translate(locale, "contact.name")}
        <input
          name="name"
          autoComplete="name"
          maxLength={limits.name}
          required
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </label>
      <label>
        {translate(locale, "contact.email")}
        <input
          name="email"
          type="email"
          autoComplete="email"
          maxLength={limits.email}
          required
          value={email}
          onChange={(event) => setEmail(event.target.value)}
        />
      </label>
      <label>
        {translate(locale, "contact.message")}
        <textarea
          name="message"
          rows={7}
          maxLength={limits.message}
          required
          value={message}
          onChange={(event) => setMessage(event.target.value)}
        />
      </label>
      <button type="submit" disabled={mutation.isPending}>{translate(locale, "contact.submit")}</button>
    </form>
  );

  return (
    <Rise when="mount">
      <section className="contact-page">
        <div className="page-stack">
          <h1>{translate(locale, "contact.recruiter.title")}</h1>
          <p className="section-lead">{translate(locale, "contact.recruiter.lead")}</p>
        </div>
        {form}
      </section>
    </Rise>
  );
}
