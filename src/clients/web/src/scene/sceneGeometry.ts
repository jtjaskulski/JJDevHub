import { BufferGeometry, ExtrudeGeometry, Float32BufferAttribute, LatheGeometry, Shape, Vector2, Vector3 } from "three";

type Point = [number, number];

const fronds = 11;
const leaflets = 15;

export const carBody = profile([[-0.94, 0.2], [-0.98, 0.45], [-0.55, 0.53], [0.3, 0.5], [0.9, 0.37], [0.98, 0.2]], 0.78);
export const carCabin = profile([[-0.66, 0.5], [-0.4, 0.77], [0.02, 0.77], [0.42, 0.48]], 0.62);
export const boatHull = profile([[-1, 0.34], [-0.84, 0], [0.7, 0], [1.15, 0.4]], 0.5);
export const boatSail = profile([[-0.7, 0.55], [0.12, 0.6], [0.12, 2.6]], 0.02);
export const boatJib = profile([[0.2, 0.6], [0.95, 0.55], [0.2, 2.1]], 0.02);
export const palmTrunk = trunkGeometry();
export const palmCrown = crownGeometry();

function profile(points: Point[], width: number): ExtrudeGeometry {
  const shape = new Shape(points.map(([x, y]) => new Vector2(x, y)));
  const bevel = Math.min(0.04, width / 4);
  const geometry = new ExtrudeGeometry(shape, {
    depth: width - bevel * 2,
    bevelSize: bevel,
    bevelThickness: bevel,
    bevelSegments: 2,
  });
  return geometry.translate(0, 0, bevel - width / 2);
}

function trunkGeometry(): LatheGeometry {
  const rings = 12;
  const points: Vector2[] = [];
  for (let ring = 0; ring < rings; ring += 1) {
    const radius = 0.15 - 0.075 * (ring / rings);
    points.push(new Vector2(radius * 0.86, ring / rings));
    points.push(new Vector2(radius, (ring + 0.8) / rings));
  }
  points.push(new Vector2(0.07, 1));
  const geometry = new LatheGeometry(points, 9);
  const position = geometry.getAttribute("position");
  for (let index = 0; index < position.count; index += 1) {
    position.setX(index, position.getX(index) + trunkBend(position.getY(index)));
  }
  geometry.computeVertexNormals();
  return geometry;
}

export function trunkBend(height: number): number {
  return 0.55 * height * height;
}

function crownGeometry(): BufferGeometry {
  const values: number[] = [];
  for (let frond = 0; frond < fronds; frond += 1) {
    const yaw = (frond / fronds) * Math.PI * 2;
    const lift = frond % 2 === 0 ? 0.95 : 0.35;
    addFrond(values, yaw, lift);
  }
  const geometry = new BufferGeometry();
  geometry.setAttribute("position", new Float32BufferAttribute(values, 3));
  geometry.computeVertexNormals();
  return geometry;
}

function addFrond(values: number[], yaw: number, lift: number): void {
  const side = new Vector3(-Math.sin(yaw), 0, Math.cos(yaw));
  for (let index = 0; index < leaflets; index += 1) {
    const from = frondPoint(yaw, lift, index / leaflets);
    const to = frondPoint(yaw, lift, (index + 1) / leaflets);
    const along = to.clone().sub(from);
    const length = 0.16 + 0.5 * Math.sin(Math.PI * (0.12 + (0.8 * index) / leaflets));
    for (const direction of [-1, 1]) {
      const tip = from.clone().addScaledVector(side, direction * length).addScaledVector(along, 2.2);
      tip.y -= length * 0.42;
      values.push(...from.toArray(), ...to.toArray(), ...tip.toArray());
    }
  }
}

function frondPoint(yaw: number, lift: number, share: number): Vector3 {
  const reach = 1.75 * share;
  return new Vector3(Math.cos(yaw) * reach, lift * share - 1.35 * share * share, Math.sin(yaw) * reach);
}
