import { umbrellas } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";

export function SceneUmbrellas({ palette }: { palette: ScenePalette }) {
  const shades = umbrellas.map((umbrella) => (
    <group key={umbrella.id} position={[umbrella.x, 1.9, umbrella.z]}>
      <mesh castShadow>
        <coneGeometry args={[1.15, 0.5, 10]} />
        <meshLambertMaterial color={palette.tone[umbrella.tone]} flatShading />
      </mesh>
      <mesh position={[0, 0.16, 0]}>
        <coneGeometry args={[0.5, 0.23, 10]} />
        <meshLambertMaterial color={palette.trim} flatShading />
      </mesh>
    </group>
  ));
  return <group>{shades}</group>;
}
