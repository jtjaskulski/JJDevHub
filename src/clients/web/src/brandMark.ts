export type MarkColors = { top: string; middle: string; bottom: string };
export type MarkGap = { y: number; height: number };

export const markSize = 64;
export const markMiddle = 0.46;
export const markLetters = "M27.5 17V37a6 6 0 0 1-12 0M48.5 17V37a6 6 0 0 1-12 0";
export const markStroke = 6.6;
export const markHalo = 12;

export const markGaps: MarkGap[] = [
  { y: 49, height: 1.8 },
  { y: 52.8, height: 2.4 },
  { y: 57.4, height: 3 },
];

const iconGaps: MarkGap[] = [{ y: 50, height: 4 }];

export function markSvg(colors: MarkColors, background?: string): string {
  const half = markSize / 2;
  const plate = background === undefined ? "" : `<rect width="${markSize}" height="${markSize}" fill="${background}"/>`;
  const frame = background === undefined ? "" : ` transform="translate(${half} ${half}) scale(.8) translate(-${half} -${half})"`;
  const gaps = background === undefined ? iconGaps : markGaps;
  return [
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${markSize} ${markSize}">`,
    `<linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop stop-color="${colors.top}"/>`,
    `<stop offset="${markMiddle}" stop-color="${colors.middle}"/><stop offset="1" stop-color="${colors.bottom}"/></linearGradient>`,
    `<mask id="m"><circle cx="${half}" cy="${half}" r="30" fill="white"/>`,
    ...gaps.map((gap) => `<rect y="${gap.y}" width="${markSize}" height="${gap.height}" fill="black"/>`),
    `<path d="${markLetters}" fill="none" stroke="white" stroke-width="${markHalo}"/>`,
    `<path d="${markLetters}" fill="none" stroke="black" stroke-width="${markStroke}"/></mask>`,
    `${plate}<g${frame}><rect width="${markSize}" height="${markSize}" fill="url(#g)" mask="url(#m)"/></g></svg>`,
  ].join("");
}
