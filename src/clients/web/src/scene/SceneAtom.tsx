import { atomSpot } from "./sceneLayout";
import { SceneLettering } from "./SceneLettering";
import { SceneOrbit, type OrbitRing } from "./SceneOrbit";
import { type ScenePalette } from "./scenePalette";

const coreHeight = 3.1;

const orbits: OrbitRing[] = [
  { id: "orbit-a", radius: 1.12, speed: 0.9, tilt: [0.55, 0.0, 0.35], tone: "accent" },
  { id: "orbit-b", radius: 1.3, speed: -0.7, tilt: [1.2, 0.8, 0.2], tone: "pink" },
  { id: "orbit-c", radius: 1.04, speed: 1.15, tilt: [0.85, 1.6, 0.5], tone: "accent" },
  { id: "orbit-d", radius: 1.42, speed: -0.55, tilt: [1.5, 2.3, 0.9], tone: "pink" },
];

export function SceneAtom({ palette }: { palette: ScenePalette }) {
  const rings = orbits.map((orbit) => <SceneOrbit key={orbit.id} orbit={orbit} palette={palette} />);

  return (
    <group position={[atomSpot.x, 0, atomSpot.z]} rotation={[0, atomSpot.turn, 0]}>
      <mesh position={[0, 0.14, 0]} castShadow receiveShadow>
        <cylinderGeometry args={[1.35, 1.5, 0.28, 32]} />
        <meshLambertMaterial color={palette.trim} />
      </mesh>
      <mesh position={[0, 0.78, -0.25]} castShadow>
        <cylinderGeometry args={[0.5, 0.78, 1.1, 32]} />
        <meshLambertMaterial color={palette.shade} />
      </mesh>
      <mesh position={[0, 1.37, -0.25]}>
        <cylinderGeometry args={[0.56, 0.56, 0.09, 32]} />
        <meshBasicMaterial color={palette.tone.accent} />
      </mesh>
      <SceneLettering
        text="React"
        height={0.62}
        from={palette.tone.accent}
        to={palette.tone.pink}
        position={[0, 0.28, 0.72]}
      />
      <group position={[0, coreHeight, 0]}>
        {rings}
        <mesh castShadow>
          <sphereGeometry args={[0.26, 28, 28]} />
          <meshStandardMaterial
            color={palette.tone.accent}
            emissive={palette.tone.accent}
            emissiveIntensity={palette.night ? 0.9 : 0.35}
            roughness={0.2}
          />
        </mesh>
      </group>
    </group>
  );
}
