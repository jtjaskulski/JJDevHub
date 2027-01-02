import { tokens } from "@jjdevhub/theme";
import { Color, ExtrudeGeometry, Float32BufferAttribute, Path, Shape, ShapeUtils, Vector2 } from "three";

type Loop = { points: Vector2[]; area: number };

const size = 140;
const pad = 4;
const tolerance = 0.14;
const family = `"${tokens.font.family} Variable"`;
const font = `900 ${size}px ${family}, "${tokens.font.family}", sans-serif`;

export async function loadLetteringFont(): Promise<void> {
  await Promise.allSettled([document.fonts.load(`900 ${size}px ${family}`)]);
}

export function letteringGeometry(text: string, from: string, to: string): { geometry: ExtrudeGeometry; width: number } {
  const loops = traceLoops(rasterize(text));
  const points = loops.flatMap((loop) => loop.points);
  const left = Math.min(...points.map((point) => point.x));
  const right = Math.max(...points.map((point) => point.x));
  const bottom = Math.min(...points.map((point) => point.y));
  const scale = 1 / (Math.max(...points.map((point) => point.y)) - bottom);
  for (const point of points) {
    point.set((point.x - (left + right) / 2) * scale, (point.y - bottom) * scale);
  }

  const geometry = new ExtrudeGeometry(toShapes(loops), {
    depth: 0.24,
    bevelSize: 0.012,
    bevelThickness: 0.02,
    bevelSegments: 2,
  });
  const width = (right - left) * scale;
  paint(geometry, width, from, to);
  return { geometry, width };
}

function rasterize(text: string): ImageData {
  const canvas = document.createElement("canvas");
  const context = canvas.getContext("2d", { willReadFrequently: true });
  if (context === null) {
    return new ImageData(1, 1);
  }

  context.font = font;
  const box = context.measureText(text);
  canvas.width = Math.ceil(box.width) + pad * 2;
  canvas.height = Math.ceil(box.actualBoundingBoxAscent + box.actualBoundingBoxDescent) + pad * 2;
  context.font = font;
  context.fillText(text, pad, pad + box.actualBoundingBoxAscent);
  return context.getImageData(0, 0, canvas.width, canvas.height);
}

export function traceLoops(image: Pick<ImageData, "data" | "width" | "height">): Loop[] {
  const links = new Map<string, { to: string; point: Vector2 }>();
  const alpha = (x: number, y: number) => image.data[(y * image.width + x) * 4 + 3] / 255;
  for (let y = 0; y < image.height - 1; y += 1) {
    for (let x = 0; x < image.width - 1; x += 1) {
      const a = alpha(x, y);
      const b = alpha(x + 1, y);
      const c = alpha(x + 1, y + 1);
      const d = alpha(x, y + 1);
      const top = { key: `h${x},${y}`, point: new Vector2(x + cut(a, b), -y) };
      const low = { key: `h${x},${y + 1}`, point: new Vector2(x + cut(d, c), -y - 1) };
      const near = { key: `v${x},${y}`, point: new Vector2(x, -y - cut(a, d)) };
      const far = { key: `v${x + 1},${y}`, point: new Vector2(x + 1, -y - cut(b, c)) };
      const sides = [
        { inside: a > 0.5, before: near, after: top },
        { inside: b > 0.5, before: top, after: far },
        { inside: c > 0.5, before: far, after: low },
        { inside: d > 0.5, before: low, after: near },
      ];
      sides.forEach((corner, index) => {
        if (!corner.inside || sides[(index + 3) % 4].inside) {
          return;
        }
        let last = index;
        while (sides[(last + 1) % 4].inside) {
          last += 1;
        }
        links.set(corner.before.key, { to: sides[last % 4].after.key, point: corner.before.point });
      });
    }
  }
  return collectLoops(links);
}

function cut(from: number, to: number): number {
  return from === to ? 0.5 : Math.min(1, Math.max(0, (0.5 - from) / (to - from)));
}

function collectLoops(links: Map<string, { to: string; point: Vector2 }>): Loop[] {
  const loops: Loop[] = [];
  for (const start of [...links.keys()]) {
    const points: Vector2[] = [];
    let link = links.get(start);
    let key = start;
    while (link !== undefined) {
      points.push(link.point);
      links.delete(key);
      key = link.to;
      link = links.get(key);
    }
    if (points.length > 8) {
      const kept = simplify(points);
      loops.push({ points: kept, area: ShapeUtils.area(kept) });
    }
  }
  return loops;
}

function simplify(points: Vector2[]): Vector2[] {
  const kept = [points[0]];
  let anchor = 0;
  for (let index = 2; index < points.length; index += 1) {
    const between = points.slice(anchor + 1, index);
    if (between.some((point) => offLine(point, points[anchor], points[index]) > tolerance)) {
      anchor = index - 1;
      kept.push(points[anchor]);
    }
  }
  return kept;
}

function offLine(point: Vector2, from: Vector2, to: Vector2): number {
  const line = to.clone().sub(from);
  return Math.abs(line.cross(point.clone().sub(from))) / Math.max(line.length(), 0.001);
}

function toShapes(loops: Loop[]): Shape[] {
  const outlines = loops.filter((loop) => loop.area > 0);
  const holes = loops.filter((loop) => loop.area < 0);
  return outlines.map((outline) => {
    const shape = new Shape(outline.points);
    const xs = outline.points.map((point) => point.x);
    const inside = holes.filter((hole) => hole.points[0].x > Math.min(...xs) && hole.points[0].x < Math.max(...xs));
    shape.holes.push(...inside.map((hole) => new Path(hole.points)));
    return shape;
  });
}

function paint(geometry: ExtrudeGeometry, width: number, from: string, to: string): void {
  const position = geometry.getAttribute("position");
  const start = new Color(from);
  const end = new Color(to);
  const values: number[] = [];
  for (let index = 0; index < position.count; index += 1) {
    values.push(...start.clone().lerp(end, Math.min(1, Math.max(0, position.getX(index) / width + 0.5))).toArray());
  }
  geometry.setAttribute("color", new Float32BufferAttribute(values, 3));
}
