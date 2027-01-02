export type SceneBox = {
  x: number;
  y: number;
  z: number;
  w: number;
  h: number;
  d: number;
  color: string;
  tilt?: number;
};

export type SceneParts = { solid: SceneBox[]; glow: SceneBox[] };

export function joinParts(parts: SceneParts[]): SceneParts {
  return {
    solid: parts.flatMap((part) => part.solid),
    glow: parts.flatMap((part) => part.glow),
  };
}
