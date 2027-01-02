import { type Tower } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { type SceneBox, type SceneParts } from "./sceneParts";

const tiers = [
  { share: 0.6, scale: 1 },
  { share: 0.27, scale: 0.78 },
  { share: 0.13, scale: 0.5 },
];
const windowStep = 0.84;
const rowStep = 1.05;

export function towerParts(tower: Tower, palette: ScenePalette): SceneParts {
  const solid: SceneBox[] = [];
  const glow: SceneBox[] = [];
  const { x, z } = tower;
  let floor = 0;

  for (const tier of tiers) {
    const w = tower.w * tier.scale;
    const d = tower.d * tier.scale;
    const h = tower.h * tier.share;
    solid.push({ x, y: floor + h / 2, z, w, h, d, color: palette.tower[tower.tone] });
    solid.push({ x, y: floor + h - 0.12, z, w: w + 0.24, h: 0.24, d: d + 0.24, color: palette.shade });
    for (const pane of tierWindows(tower, { floor, w, d, h })) {
      const target = palette.night && pane.lit ? glow : solid;
      target.push({ ...pane.box, color: palette.night && pane.lit ? palette.lit : palette.glass });
    }
    floor += h;
  }

  if (tower.mast > 0) {
    solid.push({ x, y: floor + tower.mast / 2, z, w: 0.16, h: tower.mast, d: 0.16, color: palette.shade });
    glow.push({ x, y: floor + tower.mast, z, w: 0.34, h: 0.34, d: 0.34, color: palette.tone.pink });
  }
  return { solid, glow };
}

function tierWindows(
  tower: Tower,
  tier: { floor: number; w: number; d: number; h: number },
): Array<{ lit: boolean; box: Omit<SceneBox, "color"> }> {
  const panes: Array<{ lit: boolean; box: Omit<SceneBox, "color"> }> = [];
  const roadSide = tower.x < 0 ? 1 : -1;
  const rows = Math.floor((tier.h - 0.5) / rowStep);
  const front = Math.floor((tier.w - 0.3) / windowStep);
  const side = Math.floor((tier.d - 0.3) / windowStep);
  for (let row = 0; row < rows; row += 1) {
    const y = tier.floor + 0.7 + row * rowStep;
    for (let col = 0; col < front; col += 1) {
      const x = tower.x + (col - (front - 1) / 2) * windowStep;
      panes.push({ lit: isLit(tower, row, col), box: { x, y, z: tower.z + tier.d / 2, w: 0.5, h: 0.6, d: 0.08 } });
    }
    for (let col = 0; col < side; col += 1) {
      const z = tower.z + (col - (side - 1) / 2) * windowStep;
      const x = tower.x + (roadSide * tier.w) / 2;
      panes.push({ lit: isLit(tower, row, col + 7), box: { x, y, z, w: 0.08, h: 0.6, d: 0.5 } });
    }
  }
  return panes;
}

function isLit(tower: Tower, row: number, col: number): boolean {
  return (row * 7 + col * 11 + Math.round(tower.h * 3)) % 5 < 3;
}
