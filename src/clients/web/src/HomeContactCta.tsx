import { Link } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { Rise } from "./Rise";

export function HomeContactCta({ locale, localePath }: { locale: Locale; localePath: string }) {
  return (
    <section className="home-section">
      <Rise>
        <h2>{translate(locale, "home.contactTitle")}</h2>
      </Rise>
      <Rise>
        <p className="section-lead">{translate(locale, "home.contactLead")}</p>
      </Rise>
      <div className="hero-actions">
        <Link className="button" to={`${localePath}/contact`}>
          {translate(locale, "home.ctaContact")}
        </Link>
      </div>
    </section>
  );
}
