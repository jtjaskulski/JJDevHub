import { useEffect, useMemo } from "react";
import { BackSide, Color, ShaderMaterial, Vector3 } from "three";
import { type ScenePalette } from "./scenePalette";

const skyVertex = `
varying vec3 vWorld;
void main() {
  vec4 world = modelMatrix * vec4(position, 1.0);
  vWorld = world.xyz;
  gl_Position = projectionMatrix * viewMatrix * world;
}
`;

const skyFragment = `
uniform vec3 top;
uniform vec3 middle;
uniform vec3 horizon;
uniform vec3 disc;
uniform vec3 glow;
uniform vec3 discDirection;
uniform float discSize;
uniform float stars;
varying vec3 vWorld;

float hash(vec2 p) {
  return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
  vec2 cell = floor(p);
  vec2 f = fract(p);
  f = f * f * (3.0 - 2.0 * f);
  float low = mix(hash(cell), hash(cell + vec2(1.0, 0.0)), f.x);
  float high = mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), f.x);
  return mix(low, high, f.y);
}

void main() {
  vec3 direction = normalize(vWorld - cameraPosition);
  float height = max(direction.y, 0.0);
  vec3 color = mix(horizon, middle, smoothstep(0.0, 0.2, height));
  color = mix(color, top, smoothstep(0.14, 0.55, height));
  float cloud = noise(vec2(direction.x * 5.0, direction.y * 26.0)) * 0.6
    + noise(vec2(direction.x * 13.0 + 4.0, direction.y * 60.0)) * 0.4;
  float band = smoothstep(0.03, 0.12, height) * (1.0 - smoothstep(0.24, 0.5, height));
  color = mix(color, glow, smoothstep(0.52, 0.8, cloud) * band * 0.42);
  float angle = acos(clamp(dot(direction, discDirection), -1.0, 1.0));
  color = mix(color, glow, exp(-angle * 9.0) * 0.6);
  color = mix(color, disc, 1.0 - smoothstep(discSize, discSize + 0.003, angle));
  vec2 grid = vec2(direction.x, direction.y) * 90.0;
  float star = step(0.985, hash(floor(grid))) * smoothstep(0.35, 0.0, length(fract(grid) - 0.5));
  color += star * stars * smoothstep(0.12, 0.4, height);
  gl_FragColor = vec4(color, 1.0);
  #include <colorspace_fragment>
}
`;

export function SceneSky({ palette }: { palette: ScenePalette }) {
  const material = useMemo(() => skyMaterial(palette), [palette]);

  useEffect(() => {
    return () => {
      material.dispose();
    };
  }, [material]);

  return (
    <mesh material={material} frustumCulled={false}>
      <sphereGeometry args={[180, 32, 20]} />
    </mesh>
  );
}

function skyMaterial(palette: ScenePalette): ShaderMaterial {
  const direction = palette.night ? new Vector3(0.14, 0.27, -1) : new Vector3(-0.045, 0.075, -1);
  return new ShaderMaterial({
    side: BackSide,
    depthWrite: false,
    uniforms: {
      top: { value: new Color(palette.skyTop) },
      middle: { value: new Color(palette.skyMid) },
      horizon: { value: new Color(palette.skyHorizon) },
      disc: { value: new Color(palette.sun) },
      glow: { value: new Color(palette.sunGlow) },
      discDirection: { value: direction.normalize() },
      discSize: { value: palette.night ? 0.03 : 0.07 },
      stars: { value: palette.night ? 0.8 : 0 },
    },
    vertexShader: skyVertex,
    fragmentShader: skyFragment,
  });
}
