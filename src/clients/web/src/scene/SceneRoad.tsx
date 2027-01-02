import { MeshReflectorMaterial } from "@react-three/drei";
import { roadHalf } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { streetCentre, streetLength } from "./streetParts";

export function SceneRoad({ palette, detailed }: { palette: ScenePalette; detailed: boolean }) {
  const wet = palette.night && detailed;
  const surface = wet ? (
    <MeshReflectorMaterial
      color={palette.road}
      resolution={512}
      blur={[240, 60]}
      mixBlur={1}
      mixStrength={9}
      mirror={0.5}
      roughness={0.7}
      metalness={0.3}
    />
  ) : (
    <meshLambertMaterial color={palette.road} />
  );

  return (
    <mesh rotation={[-Math.PI / 2, 0, 0]} position={[0, 0.015, streetCentre]} receiveShadow>
      <planeGeometry args={[roadHalf * 2, streetLength]} />
      {surface}
    </mesh>
  );
}
