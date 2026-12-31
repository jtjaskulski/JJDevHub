import { tokens } from "@jjdevhub/theme";

const space = tokens.space;
const size = tokens.font.size;
const duration = tokens.duration;
const weight = tokens.font.weight;

export const themeStyle = [
  paletteBlock(":root,[data-theme=\"day\"]", tokens.color.day),
  paletteBlock("[data-theme=\"night\"]", tokens.color.night),
  ":root{",
  `--jj-font:"${tokens.font.family} Variable","${tokens.font.family}",sans-serif;`,
  `--jj-font-mono:"${tokens.font.mono} Variable","${tokens.font.mono}",monospace;`,
  `--jj-space-xs:${space.xs}px;`,
  `--jj-space-sm:${space.sm}px;`,
  `--jj-space-md:${space.md}px;`,
  `--jj-space-lg:${space.lg}px;`,
  `--jj-space-xl:${space.xl}px;`,
  `--jj-space-xxl:${space.xxl}px;`,
  `--jj-space-xxxl:${space.xxxl}px;`,
  `--jj-radius:${tokens.radius}px;`,
  `--jj-size-sm:${size.sm}px;`,
  `--jj-size-md:${size.md}px;`,
  `--jj-size-lg:${size.lg}px;`,
  `--jj-size-xl:${size.xl}px;`,
  `--jj-size-display:${size.display}px;`,
  `--jj-weight-regular:${weight.regular};`,
  `--jj-weight-medium:${weight.medium};`,
  `--jj-weight-bold:${weight.bold};`,
  `--jj-duration-fast:${duration.fast}ms;`,
  `--jj-duration-base:${duration.base}ms;`,
  `--jj-duration-slow:${duration.slow}ms;`,
  "}",
].join("");

function paletteBlock(
  selector: string,
  palette: (typeof tokens.color)["day"] | (typeof tokens.color)["night"],
): string {
  return [
    `${selector}{`,
    `--jj-canvas:${palette.canvas};`,
    `--jj-ink:${palette.ink};`,
    `--jj-muted:${palette.muted};`,
    `--jj-surface:${palette.surface};`,
    `--jj-accent:${palette.accent};`,
    `--jj-pink:${palette.pink};`,
    `--jj-orange:${palette.orange};`,
    `--jj-gold:${palette.gold};`,
    `--jj-shadow:${palette.shadow};`,
    "}",
  ].join("");
}
