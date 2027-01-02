import { hotelFront, type Hotel } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { type SceneBox, type SceneParts } from "./sceneParts";

type Panel = { along: number; y: number; out: number; width: number; h: number; thick: number; color: string };

export const lobbyHeight = 1.45;

const storey = 0.98;
const depth = 5;
const bays = 5;
const centreOut = 0.28;

export function hotelRoof(hotel: Hotel): number {
  return lobbyHeight + hotel.floors * storey + 0.15;
}

export function hotelParts(hotel: Hotel, palette: ScenePalette): SceneParts {
  const solid: SceneBox[] = [];
  const glow: SceneBox[] = [];
  const wall = palette.wall[hotel.body];
  const neon = palette.tone[hotel.neon];
  const roof = hotelRoof(hotel);
  const bay = (hotel.width - 0.3) / bays;
  const masses = [
    { width: hotel.width, top: roof - storey, out: 0 },
    { width: bay * 3 + 0.1, top: roof, out: 0.08 },
    { width: bay, top: roof + 0.75, out: centreOut },
  ];

  for (const mass of masses) {
    solid.push(block(hotel, mass, wall));
    solid.push(panel(hotel, { along: 0, y: mass.top, out: mass.out, width: mass.width + 0.12, h: 0.12, thick: 0.3, color: palette.trim }));
    glow.push(panel(hotel, { along: 0, y: mass.top - 0.11, out: mass.out + 0.06, width: mass.width, h: 0.06, thick: 0.08, color: neon }));
  }
  for (const along of [-0.26, 0, 0.26]) {
    solid.push(panel(hotel, { along, y: roof + 0.5, out: centreOut + 0.06, width: 0.1, h: 1.1, thick: 0.16, color: palette.trim }));
  }

  for (let floor = 0; floor < hotel.floors; floor += 1) {
    for (let index = 0; index < bays; index += 1) {
      const slot = index - (bays - 1) / 2;
      if (floor === hotel.floors - 1 && Math.abs(slot) > 1) {
        continue;
      }
      const lit = palette.night && (floor * 3 + index * 2 + hotel.name.length) % 5 < 3;
      const out = slot === 0 ? centreOut : Math.abs(slot) === 1 ? 0.08 : 0;
      const y = lobbyHeight + 0.5 + floor * storey;
      addWindow(hotel, { solid, glow }, palette, { along: slot * bay, y, out, lit });
    }
  }
  addSideWindows(hotel, { solid, glow }, palette);
  addLobby(hotel, { solid, glow }, palette, bay);
  return { solid, glow };
}

function addWindow(
  hotel: Hotel,
  parts: SceneParts,
  palette: ScenePalette,
  spot: { along: number; y: number; out: number; lit: boolean },
): void {
  const { along, y, out, lit } = spot;
  parts.solid.push(panel(hotel, { along, y, out, width: 0.84, h: 0.6, thick: 0.1, color: palette.trim }));
  parts.solid.push(panel(hotel, { along, y: y + 0.36, out: out + 0.14, width: 0.98, h: 0.07, thick: 0.34, color: palette.tone[hotel.neon] }));
  for (const shift of [-0.26, 0, 0.26]) {
    const pane = { along: along + shift, y, out: out + 0.03, width: 0.22, h: 0.48, thick: 0.1 };
    const target = lit ? parts.glow : parts.solid;
    target.push(panel(hotel, { ...pane, color: lit ? palette.lit : palette.glass }));
  }
}

function addSideWindows(hotel: Hotel, parts: SceneParts, palette: ScenePalette): void {
  const z = hotel.z + hotel.width / 2;
  for (let floor = 0; floor < hotel.floors - 1; floor += 1) {
    const y = lobbyHeight + 0.5 + floor * storey;
    parts.solid.push({ x: hotelFront - depth / 2, y: y + 0.44, z, w: depth, h: 0.06, d: 0.12, color: palette.trim });
    for (let index = 0; index < 3; index += 1) {
      const x = hotelFront - 0.9 - index * 1.5;
      const lit = palette.night && (floor + index * 2 + hotel.name.length) % 3 === 0;
      parts.solid.push({ x, y, z, w: 0.84, h: 0.6, d: 0.1, color: palette.trim });
      const target = lit ? parts.glow : parts.solid;
      target.push({ x, y, z: z + 0.03, w: 0.7, h: 0.48, d: 0.1, color: lit ? palette.lit : palette.glass });
    }
  }
}

function addLobby(hotel: Hotel, parts: SceneParts, palette: ScenePalette, bay: number): void {
  const { solid, glow } = parts;
  const width = hotel.width;
  const y = lobbyHeight / 2;
  solid.push(panel(hotel, { along: 0, y, out: 0.05, width, h: lobbyHeight, thick: 0.3, color: palette.wall[hotel.neon] }));
  solid.push(panel(hotel, { along: 0, y: lobbyHeight, out: 0.45, width: width + 0.1, h: 0.12, thick: 1, color: palette.trim }));
  glow.push(panel(hotel, { along: 0, y: lobbyHeight, out: 0.96, width: width + 0.1, h: 0.07, thick: 0.06, color: palette.tone[hotel.neon] }));
  for (const slot of [-2, -1, 1, 2]) {
    solid.push(panel(hotel, { along: slot * bay, y: 0.72, out: 0.18, width: bay * 0.78, h: 0.82, thick: 0.1, color: palette.glass }));
    solid.push(panel(hotel, { along: (slot - Math.sign(slot) / 2) * bay, y, out: 0.24, width: 0.16, h: lobbyHeight, thick: 0.2, color: palette.trim }));
  }
  glow.push(panel(hotel, { along: 0, y: 0.62, out: 0.18, width: 0.74, h: 1.05, thick: 0.1, color: palette.lit }));
  solid.push(panel(hotel, { along: 0, y: 0.62, out: 0.22, width: 0.06, h: 1.05, thick: 0.1, color: palette.shade }));
}

function block(hotel: Hotel, mass: { width: number; top: number; out: number }, color: string): SceneBox {
  const x = hotelFront + mass.out - depth / 2;
  return { x, y: mass.top / 2, z: hotel.z, w: depth, h: mass.top, d: mass.width, color };
}

function panel(hotel: Hotel, part: Panel): SceneBox {
  const { y, h, color } = part;
  return { x: hotelFront + part.out, y, z: hotel.z + part.along, w: part.thick, h, d: part.width, color };
}
