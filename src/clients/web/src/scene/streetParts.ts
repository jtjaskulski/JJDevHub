import { hotelFront, roadHalf, umbrellas } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { type SceneBox, type SceneParts } from "./sceneParts";

export const streetLength = 90;
export const streetCentre = -15;

const kerb = 0.14;
const promenadeEnd = 4.5;
const lampStep = 8;
const lifeguard = { x: 8.6, z: -13 };

export function streetParts(palette: ScenePalette): SceneParts {
  const solid = [...ground(palette), ...markings(palette), ...promenade(palette), ...beach(palette), ...lifeguardHut(palette)];
  const glow: SceneBox[] = [];
  for (let z = 1; z > -40; z -= lampStep) {
    for (const side of [-1, 1]) {
      const x = side * (roadHalf + 0.3);
      solid.push({ x, y: 1.5, z, w: 0.09, h: 3, d: 0.09, color: palette.shade });
      solid.push({ x, y: 0.2, z, w: 0.24, h: 0.4, d: 0.24, color: palette.shade });
      solid.push({ x: x - side * 0.3, y: 3, z, w: 0.7, h: 0.08, d: 0.1, color: palette.shade });
      glow.push({ x: x - side * 0.56, y: 2.92, z, w: 0.26, h: 0.1, d: 0.16, color: palette.lit });
    }
  }
  return { solid, glow };
}

function ground(palette: ScenePalette): SceneBox[] {
  const strip = { z: streetCentre, d: streetLength };
  const leftWidth = -roadHalf - hotelFront;
  const rightWidth = promenadeEnd - roadHalf;
  return [
    { ...strip, x: 24, y: -0.5, w: 39, h: 1, color: palette.sand },
    { ...strip, x: -30, y: -0.5, w: 52.6, h: 1, color: palette.pavement },
    { ...strip, x: -roadHalf - leftWidth / 2, y: kerb / 2, w: leftWidth, h: kerb, color: palette.pavement },
    { ...strip, x: roadHalf + rightWidth / 2, y: kerb / 2, w: rightWidth, h: kerb, color: palette.pavement },
    { ...strip, x: -roadHalf, y: kerb / 2, w: 0.14, h: kerb + 0.04, color: palette.trim },
    { ...strip, x: roadHalf, y: kerb / 2, w: 0.14, h: kerb + 0.04, color: palette.trim },
    { ...strip, x: promenadeEnd, y: 0.22, w: 0.22, h: 0.44, color: palette.trim },
    { x: 21, y: 0.1, z: -48, w: 33, h: 0.6, d: 26, color: palette.leaf },
  ];
}

function markings(palette: ScenePalette): SceneBox[] {
  const boxes: SceneBox[] = [];
  for (let z = 24; z > -56; z -= 2.6) {
    boxes.push({ x: 0, y: 0.03, z, w: 0.1, h: 0.02, d: 1.3, color: palette.line });
  }
  for (let x = -1.75; x <= 1.8; x += 0.5) {
    boxes.push({ x, y: 0.035, z: -1.5, w: 0.26, h: 0.02, d: 1.5, color: palette.trim });
  }
  return boxes;
}

function promenade(palette: ScenePalette): SceneBox[] {
  const boxes: SceneBox[] = [];
  for (let z = 22; z > -50; z -= 1.6) {
    boxes.push({ x: 3.3, y: kerb + 0.01, z, w: 1.9, h: 0.02, d: 0.8, color: palette.tile });
  }
  for (let z = 6; z > -36; z -= lampStep) {
    boxes.push({ x: 3.95, y: 0.46, z, w: 0.46, h: 0.07, d: 1.4, color: palette.trunk });
    boxes.push({ x: 4.16, y: 0.74, z, w: 0.06, h: 0.4, d: 1.4, color: palette.trunk });
    boxes.push({ x: 3.95, y: 0.28, z: z - 0.55, w: 0.4, h: 0.32, d: 0.08, color: palette.shade });
    boxes.push({ x: 3.95, y: 0.28, z: z + 0.55, w: 0.4, h: 0.32, d: 0.08, color: palette.shade });
    boxes.push({ x: 3.95, y: 0.34, z: z - 3.6, w: 0.6, h: 0.42, d: 1.5, color: palette.trim });
    boxes.push({ x: 3.95, y: 0.7, z: z - 3.6, w: 0.5, h: 0.34, d: 1.36, color: palette.leaf });
  }
  return boxes;
}

function beach(palette: ScenePalette): SceneBox[] {
  return umbrellas.flatMap((umbrella) => {
    const color = palette.tone[umbrella.tone];
    const { x, z } = umbrella;
    return [
      { x, y: 0.95, z, w: 0.06, h: 1.9, d: 0.06, color: palette.trim },
      ...[-0.62, 0.62].flatMap((side) => [
        { x: x + side, y: 0.24, z: z + 0.2, w: 0.58, h: 0.08, d: 1.3, color: palette.trim },
        { x: x + side, y: 0.3, z: z + 0.35, w: 0.46, h: 0.05, d: 0.95, color },
        { x: x + side, y: 0.47, z: z - 0.6, w: 0.58, h: 0.08, d: 0.66, color: palette.trim, tilt: 0.75 },
        { x: x + side, y: 0.1, z: z + 0.65, w: 0.5, h: 0.2, d: 0.06, color: palette.shade },
        { x: x + side, y: 0.1, z: z - 0.3, w: 0.5, h: 0.2, d: 0.06, color: palette.shade },
      ]),
    ];
  });
}

function lifeguardHut(palette: ScenePalette): SceneBox[] {
  const { x, z } = lifeguard;
  const legs = [-0.8, 0.8].flatMap((side) =>
    [-0.7, 0.7].map((end) => ({ x: x + side, y: 0.6, z: z + end, w: 0.12, h: 1.2, d: 0.12, color: palette.trim })),
  );
  return [
    ...legs,
    { x, y: 1.24, z: z + 0.2, w: 2.4, h: 0.12, d: 2.4, color: palette.trim },
    { x, y: 1.95, z: z - 0.2, w: 1.6, h: 1.3, d: 1.4, color: palette.tone.mint },
    { x, y: 2.02, z: z + 0.5, w: 0.9, h: 0.6, d: 0.08, color: palette.glass },
    { x, y: 2.68, z: z - 0.05, w: 2.2, h: 0.16, d: 2.2, color: palette.tone.pink },
    { x, y: 2.84, z: z - 0.05, w: 1.3, h: 0.16, d: 1.3, color: palette.tone.gold },
    { x, y: 1.62, z: z + 1.36, w: 2.4, h: 0.06, d: 0.06, color: palette.tone.pink },
    { x, y: 0.62, z: z + 2.3, w: 0.8, h: 0.08, d: 2.3, color: palette.trim, tilt: 0.56 },
  ];
}
