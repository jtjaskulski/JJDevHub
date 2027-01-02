import { tokens } from "@jjdevhub/theme";
import { Color, SRGBColorSpace } from "three";
import { type ThemeName } from "../theme";
import { type Tone } from "./sceneLayout";

export type ScenePalette = {
  night: boolean;
  tone: Record<Tone, string>;
  wall: Record<Tone, string>;
  tower: Record<Tone, string>;
  skyTop: string;
  skyMid: string;
  skyHorizon: string;
  sun: string;
  sunGlow: string;
  sea: string;
  seaDeep: string;
  foam: string;
  sand: string;
  road: string;
  line: string;
  pavement: string;
  tile: string;
  trim: string;
  shade: string;
  glass: string;
  lit: string;
  trunk: string;
  leaf: string;
  rubber: string;
};

const mintTurn = -0.235;
const seaTurn = -0.19;
const deepTurn = -0.1;

export function scenePalette(theme: ThemeName): ScenePalette {
  const night = theme === "night";
  const base = night ? tokens.color.night : tokens.color.day;
  const dark = tokens.color.night.canvas;
  const light = tokens.color.day.canvas;
  const tone = {
    pink: base.pink,
    gold: base.gold,
    accent: base.accent,
    orange: base.orange,
    mint: turn(base.accent, mintTurn, 0.62, night ? 0.68 : 0.62),
  };

  return {
    night,
    tone,
    wall: mapTones(tone, (color) => (night ? mix(color, dark, 0.72) : mix(color, light, 0.62))),
    tower: mapTones(tone, (color) => (night ? mix(color, dark, 0.84) : mix(color, tokens.color.day.shadow, 0.5))),
    skyTop: night ? mix(dark, base.shadow, 0.12) : mix(base.accent, light, 0.12),
    skyMid: night ? mix(dark, base.shadow, 0.42) : mix(base.pink, light, 0.22),
    skyHorizon: night ? mix(base.pink, base.shadow, 0.5) : mix(base.orange, base.gold, 0.55),
    sun: night ? base.ink : mix(base.gold, light, 0.55),
    sunGlow: night ? base.accent : mix(base.gold, light, 0.2),
    sea: turn(base.accent, seaTurn, 0.6, night ? 0.24 : 0.56),
    seaDeep: turn(base.accent, deepTurn, 0.58, night ? 0.13 : 0.42),
    foam: night ? mix(base.ink, base.accent, 0.35) : light,
    sand: night ? mix(base.orange, dark, 0.72) : mix(base.gold, light, 0.5),
    road: night ? mix(dark, base.muted, 0.06) : mix(tokens.color.day.muted, base.accent, 0.16),
    line: night ? base.gold : mix(base.gold, light, 0.4),
    pavement: night ? mix(base.pink, dark, 0.78) : mix(base.pink, light, 0.74),
    tile: night ? mix(base.accent, dark, 0.74) : mix(base.orange, light, 0.66),
    trim: night ? mix(base.ink, dark, 0.45) : light,
    shade: night ? mix(base.shadow, dark, 0.7) : mix(base.accent, light, 0.3),
    glass: night ? mix(base.shadow, dark, 0.8) : mix(tokens.color.day.shadow, tokens.color.day.ink, 0.35),
    lit: mix(base.gold, light, 0.25),
    trunk: night ? mix(base.orange, dark, 0.72) : mix(base.orange, tokens.color.day.muted, 0.55),
    leaf: turn(base.accent, mintTurn - 0.035, 0.5, night ? 0.2 : 0.31),
    rubber: dark,
  };
}

export function mix(from: string, to: string, amount: number): string {
  return new Color(from).lerp(new Color(to), amount).getStyle();
}

function turn(source: string, hue: number, saturation: number, lightness: number): string {
  const hsl = { h: 0, s: 0, l: 0 };
  new Color(source).getHSL(hsl, SRGBColorSpace);
  return new Color().setHSL(hsl.h + hue, saturation, lightness, SRGBColorSpace).getStyle();
}

function mapTones(tone: Record<Tone, string>, change: (color: string) => string): Record<Tone, string> {
  return {
    pink: change(tone.pink),
    gold: change(tone.gold),
    accent: change(tone.accent),
    orange: change(tone.orange),
    mint: change(tone.mint),
  };
}
