import { useEffect, useMemo } from "react";
import { useFrame } from "@react-three/fiber";
import { Color, ShaderMaterial } from "three";
import { shoreX } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";

const width = 150;
const length = 200;

const oceanVertex = `
varying vec3 vWorld;
void main() {
  vec4 world = modelMatrix * vec4(position, 1.0);
  vWorld = world.xyz;
  gl_Position = projectionMatrix * viewMatrix * world;
}
`;

const oceanFragment = `
uniform float time;
uniform float shore;
uniform vec3 shallow;
uniform vec3 deep;
uniform vec3 foam;
uniform vec3 horizon;
varying vec3 vWorld;

void main() {
  vec2 p = vWorld.xz;
  float line = shore + sin(p.y * 0.42) * 0.35 + sin(p.y * 1.3 + 1.0) * 0.12 + sin(time * 0.7 + p.y * 0.1) * 0.35;
  float reach = p.x - line;
  if (reach < 0.0) discard;
  float waves = sin(p.x * 1.7 - time * 0.9 + sin(p.y * 0.6) * 1.4) * sin(p.y * 1.1 + time * 0.5 + p.x * 0.3);
  vec3 color = mix(shallow, deep, smoothstep(0.0, 16.0, reach));
  color += waves * 0.035;
  float glint = smoothstep(0.86, 1.0, waves);
  float crest = smoothstep(0.35, 0.0, abs(reach - 2.1 - sin(p.y * 0.5 - time * 0.4) * 0.4)) * 0.45;
  float edge = 1.0 - smoothstep(0.1, 0.55, reach);
  color = mix(color, foam, max(max(edge, crest), glint * 0.5));
  color = mix(color, horizon, smoothstep(35.0, 130.0, distance(vWorld, cameraPosition)) * 0.85);
  gl_FragColor = vec4(color, 1.0);
  #include <colorspace_fragment>
}
`;

export function SceneOcean({ palette }: { palette: ScenePalette }) {
  const material = useMemo(() => oceanMaterial(palette), [palette]);

  useFrame(({ clock }) => {
    material.uniforms.time.value = clock.elapsedTime;
  });

  useEffect(() => {
    return () => {
      material.dispose();
    };
  }, [material]);

  return (
    <mesh material={material} rotation={[-Math.PI / 2, 0, 0]} position={[shoreX - 1.5 + width / 2, 0.04, -60]}>
      <planeGeometry args={[width, length]} />
    </mesh>
  );
}

function oceanMaterial(palette: ScenePalette): ShaderMaterial {
  return new ShaderMaterial({
    uniforms: {
      time: { value: 0 },
      shore: { value: shoreX },
      shallow: { value: new Color(palette.sea) },
      deep: { value: new Color(palette.seaDeep) },
      foam: { value: new Color(palette.foam) },
      horizon: { value: new Color(palette.skyHorizon) },
    },
    vertexShader: oceanVertex,
    fragmentShader: oceanFragment,
  });
}
