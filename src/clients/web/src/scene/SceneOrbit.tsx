import { useRef } from "react";
import { useFrame } from "@react-three/fiber";
import { type Group, type Mesh } from "three";
import { type ScenePalette } from "./scenePalette";

export type OrbitRing = {
  id: string;
  radius: number;
  speed: number;
  tilt: [number, number, number];
  tone: "accent" | "pink";
};

export function SceneOrbit({ orbit, palette }: { orbit: OrbitRing; palette: ScenePalette }) {
  const carrier = useRef<Group>(null);
  const electron = useRef<Mesh>(null);
  const color = palette.tone[orbit.tone];

  useFrame(({ clock }) => {
    const turn = clock.elapsedTime * orbit.speed;
    const angle = turn * 2.4;
    carrier.current?.rotation.set(orbit.tilt[0], orbit.tilt[1] + turn, orbit.tilt[2]);
    electron.current?.position.set(Math.cos(angle) * orbit.radius, Math.sin(angle) * orbit.radius, 0);
  });

  return (
    <group ref={carrier} rotation={orbit.tilt}>
      <mesh castShadow>
        <torusGeometry args={[orbit.radius, 0.055, 14, 80]} />
        <meshStandardMaterial
          color={color}
          emissive={color}
          emissiveIntensity={palette.night ? 0.8 : 0.35}
          roughness={0.22}
        />
      </mesh>
      <mesh ref={electron}>
        <sphereGeometry args={[0.1, 16, 16]} />
        <meshBasicMaterial color={palette.tone.gold} />
      </mesh>
    </group>
  );
}
