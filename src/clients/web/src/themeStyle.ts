import { tokens } from "@jjdevhub/theme";

const space = tokens.space;

export const themeStyle = [
  ":root{",
  `--jj-canvas:${tokens.color.canvas};`,
  `--jj-ink:${tokens.color.ink};`,
  `--jj-accent:${tokens.color.accent};`,
  `--jj-font:"${tokens.font.family} Variable","${tokens.font.family}",sans-serif;`,
  `--jj-space-xs:${space.xs}px;`,
  `--jj-space-sm:${space.sm}px;`,
  `--jj-space-md:${space.md}px;`,
  `--jj-space-lg:${space.lg}px;`,
  `--jj-space-xl:${space.xl}px;`,
  `--jj-space-xxl:${space.xxl}px;`,
  `--jj-space-xxxl:${space.xxxl}px;`,
  `--jj-radius:${tokens.radius}px;`,
  "}",
].join("");
