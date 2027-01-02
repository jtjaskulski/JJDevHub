export type Tone = "pink" | "gold" | "accent" | "orange" | "mint";
export type Lane = "away" | "toward";

export type Tower = { id: string; x: number; z: number; w: number; d: number; h: number; mast: number; tone: Tone };
export type Hotel = { id: string; name: string; z: number; width: number; floors: number; body: Tone; neon: Tone };
export type Palm = { id: string; x: number; z: number; h: number; turn: number };
export type Car = { id: string; lane: Lane; start: number; tone: Tone };
export type Boat = { id: string; x: number; z: number; scale: number; drift: number };
export type Umbrella = { id: string; x: number; z: number; tone: Tone };
export type Shot = { x: number; y: number; z: number; lookX: number; lookY: number; lookZ: number; fov: number };

export const roadHalf = 2.1;
export const hotelFront = -3.7;
export const shoreX = 11.5;
export const carLength = 1.96;

const laneX = 1.05;
const laneSpeed = { away: 2.6, toward: 3.1 };
const trafficNear = 27;
const trafficSpan = 72;

const landscapeShot: Shot = { x: 3.6, y: 3.3, z: 16, lookX: 1.8, lookY: 3, lookZ: -6, fov: 50 };
const wideShot: Shot = { x: 3.6, y: 3.3, z: 16, lookX: 0.7, lookY: 2.9, lookZ: -6, fov: 44 };
const portraitShot: Shot = { x: 3.4, y: 4, z: 20.5, lookX: 4.9, lookY: -3, lookZ: -2, fov: 72 };

export const towers: Tower[] = [
  { id: "t1", x: -24, z: -40, w: 4.2, d: 4, h: 17, mast: 0, tone: "accent" },
  { id: "t2", x: -18.5, z: -44, w: 3.8, d: 3.6, h: 23, mast: 3.5, tone: "pink" },
  { id: "t3", x: -13.4, z: -39, w: 4.4, d: 4, h: 15, mast: 0, tone: "orange" },
  { id: "t4", x: -9, z: -45, w: 3.4, d: 3.4, h: 20, mast: 3, tone: "accent" },
  { id: "t5", x: 7.2, z: -44, w: 3.6, d: 3.4, h: 21, mast: 3.5, tone: "accent" },
  { id: "t6", x: 11.6, z: -40, w: 4.2, d: 3.8, h: 14, mast: 0, tone: "pink" },
  { id: "t7", x: 16.2, z: -45, w: 3.8, d: 3.6, h: 25, mast: 4, tone: "orange" },
  { id: "t8", x: 20.8, z: -41, w: 4, d: 3.8, h: 17, mast: 0, tone: "accent" },
  { id: "t9", x: 25.4, z: -44, w: 3.4, d: 3.4, h: 12, mast: 2.5, tone: "mint" },
];

export const hotels: Hotel[] = [
  { id: "h1", name: "async", z: 7.6, width: 5.6, floors: 4, body: "mint", neon: "pink" },
  { id: "h2", name: "LINQ", z: 1.6, width: 5.8, floors: 4, body: "pink", neon: "gold" },
  { id: "h3", name: "Kestrel", z: -4.5, width: 5.8, floors: 6, body: "gold", neon: "accent" },
  { id: "h4", name: "hooks", z: -10.6, width: 5.8, floors: 4, body: "accent", neon: "pink" },
  { id: "h5", name: "Razor", z: -16.7, width: 5.8, floors: 6, body: "orange", neon: "mint" },
  { id: "h6", name: "Blazor", z: -22.8, width: 5.8, floors: 5, body: "mint", neon: "gold" },
];

export const palms: Palm[] = [
  { id: "p1", x: -2.9, z: 4.6, h: 4.4, turn: 0.4 },
  { id: "p2", x: -2.9, z: -1.5, h: 4.8, turn: 2.1 },
  { id: "p3", x: -2.9, z: -7.6, h: 4.5, turn: 4 },
  { id: "p4", x: -2.9, z: -13.7, h: 4.9, turn: 1.2 },
  { id: "p5", x: 5.2, z: -6, h: 5.2, turn: 0.2 },
  { id: "p6", x: 5.4, z: -12, h: 5.6, turn: 3.4 },
  { id: "p7", x: 5.2, z: -18, h: 5.2, turn: 5.1 },
  { id: "p8", x: 5.4, z: -25, h: 5.6, turn: 2.6 },
  { id: "p9", x: 9.7, z: 1.8, h: 5.4, turn: 2.9 },
  { id: "p10", x: 10.3, z: -2.6, h: 4.6, turn: 0.9 },
  { id: "p11", x: 8.9, z: -15.5, h: 5, turn: 4.4 },
];

export const cars: Car[] = [
  { id: "c1", lane: "away", start: 15, tone: "pink" },
  { id: "c2", lane: "away", start: 37, tone: "mint" },
  { id: "c3", lane: "away", start: 58, tone: "gold" },
  { id: "c4", lane: "toward", start: 8, tone: "accent" },
  { id: "c5", lane: "toward", start: 30, tone: "orange" },
  { id: "c6", lane: "toward", start: 52, tone: "pink" },
];

export const boats: Boat[] = [
  { id: "b1", x: 19, z: -9, scale: 1, drift: 0.16 },
  { id: "b2", x: 30, z: -22, scale: 1.5, drift: 0.11 },
  { id: "b3", x: 25, z: -2, scale: 1.1, drift: 0.13 },
];

export const umbrellas: Umbrella[] = [
  { id: "u1", x: 7.3, z: -4.2, tone: "pink" },
  { id: "u2", x: 8.9, z: -7.4, tone: "gold" },
  { id: "u3", x: 7.2, z: -10.4, tone: "mint" },
  { id: "u4", x: 9.6, z: -19, tone: "orange" },
];

export const atomSpot = { x: 6.5, z: 1, turn: -0.12 };
export const brandSpot = { x: 7.1, z: 5.6, turn: -0.16 };

export function sceneShot(aspect: number): Shot {
  if (aspect > 1.6) {
    return blendShots(landscapeShot, wideShot, Math.min(1, (aspect - 1.6) / 0.5));
  }

  return blendShots(portraitShot, landscapeShot, Math.min(1, Math.max(0, (aspect - 0.6) / 0.75)));
}

function blendShots(from: Shot, to: Shot, share: number): Shot {
  const blend = (start: number, end: number) => start + (end - start) * share;
  return {
    x: blend(from.x, to.x),
    y: blend(from.y, to.y),
    z: blend(from.z, to.z),
    lookX: blend(from.lookX, to.lookX),
    lookY: blend(from.lookY, to.lookY),
    lookZ: blend(from.lookZ, to.lookZ),
    fov: blend(from.fov, to.fov),
  };
}

export function carPlace(car: Car, time: number): { x: number; z: number } {
  const offset = (car.start + laneSpeed[car.lane] * time) % trafficSpan;
  if (car.lane === "away") {
    return { x: laneX, z: trafficNear - offset };
  }
  return { x: -laneX, z: trafficNear - trafficSpan + offset };
}
