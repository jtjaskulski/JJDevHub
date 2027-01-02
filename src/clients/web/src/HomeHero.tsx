import { lazy, Suspense, useEffect, useState } from "react";
import { Link } from "react-router";
import { motion } from "motion/react";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { tokens } from "@jjdevhub/theme";
import { type CvProfile } from "./cvEntry";
import { canUseWebGl, prefersReducedMotion } from "./webgl";

const HomeScene = lazy(async () => {
  const [scene, lettering] = await Promise.all([import("./HomeScene"), import("./scene/letteringGeometry")]);
  await lettering.loadLetteringFont();
  return { default: scene.HomeScene };
});

export function HomeHero({
  locale,
  localePath,
  profile,
}: {
  locale: Locale;
  localePath: string;
  profile: CvProfile;
}) {
  const [sceneOn, setSceneOn] = useState(false);
  const title = profile.name.length === 0 ? translate(locale, "home.heroFallback") : profile.name;
  const kicker = profile.role.length === 0 ? translate(locale, "home.kicker") : profile.role;
  const lead = profile.lead.length === 0 ? translate(locale, "home.lead") : profile.lead;
  const reduce = prefersReducedMotion();

  useEffect(() => {
    setSceneOn(canUseWebGl() && !prefersReducedMotion());
  }, []);

  return (
    <section className="hero">
      <div className="hero-stage fade-group" aria-hidden="true">
        <div className="hero-fallback" />
        {sceneOn ? (
          <Suspense fallback={null}>
            <HomeScene />
          </Suspense>
        ) : null}
      </div>
      <motion.div
        className="hero-copy fade-group"
        initial={reduce ? false : { opacity: 0, y: 16 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: tokens.duration.slow / 1000 }}
      >
        <p className="hero-kicker">{kicker}</p>
        <h1>{title}</h1>
        <p className="hero-lead">{lead}</p>
        <div className="hero-actions">
          <Link className="button" to={`${localePath}/cv`}>
            {translate(locale, "home.ctaCv")}
          </Link>
          <Link className="button button-secondary" to={`${localePath}/contact`}>
            {translate(locale, "home.ctaContact")}
          </Link>
        </div>
      </motion.div>
    </section>
  );
}
