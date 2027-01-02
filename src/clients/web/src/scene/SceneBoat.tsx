import { useRef } from "react";
import { useFrame } from "@react-three/fiber";
import { type Group } from "three";
import { boatHull, boatJib, boatSail } from "./sceneGeometry";
import { type Boat } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";

export function SceneBoat({ boat, palette }: { boat: Boat; palette: ScenePalette }) {
  const group = useRef<Group>(null);

  useFrame(({ clock }) => {
    const phase = clock.elapsedTime * boat.drift;
    group.current?.position.set(boat.x + Math.sin(phase) * 2, Math.sin(phase * 7) * 0.05, boat.z);
    group.current?.rotation.set(Math.sin(phase * 5) * 0.05, 0.35, 0);
  });

  return (
    <group ref={group} scale={boat.scale}>
      <mesh geometry={boatHull}>
        <meshLambertMaterial color={palette.trim} />
      </mesh>
      <mesh position={[0.16, 1.5, 0]}>
        <boxGeometry args={[0.05, 2.4, 0.05]} />
        <meshLambertMaterial color={palette.shade} />
      </mesh>
      <mesh geometry={boatSail}>
        <meshLambertMaterial color={palette.tone.pink} />
      </mesh>
      <mesh geometry={boatJib}>
        <meshLambertMaterial color={palette.trim} />
      </mesh>
    </group>
  );
}
