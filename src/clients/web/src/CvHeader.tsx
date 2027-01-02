import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { parseProfile } from "./cvEntry";
import { Rise } from "./Rise";

export function CvHeader({ locale, text }: { locale: Locale; text: string }) {
  const profile = parseProfile(text);
  const paragraphs = [profile.lead, ...profile.summary].filter((line) => line.length > 0);

  return (
    <Rise when="mount">
      <header className="cv-header">
        <h1>{profile.name}</h1>
        {profile.role.length === 0 ? null : <p className="cv-role">{profile.role}</p>}
        {paragraphs.map((line) => (
          <p key={line} className="section-lead">
            {line}
          </p>
        ))}
        <button type="button" className="button-secondary" onClick={() => window.print()}>
          {translate(locale, "cv.print")}
        </button>
      </header>
    </Rise>
  );
}
