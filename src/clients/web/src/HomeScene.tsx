import { useMemo, useRef, useSyncExternalStore } from "react";
import { Float } from "@react-three/drei";
import { Canvas, useFrame } from "@react-three/fiber";
import { tokens } from "@jjdevhub/theme";
import { type Group, type Points } from "three";
import { currentTheme, subscribeTheme } from "./theme";

export function HomeScene() {
  const theme = useSyncExternalStore(subscribeTheme, currentTheme, currentTheme);
  const palette = theme === "night" ? tokens.color.night : tokens.color.day;

  return (
    <Canvas
      className="hero-scene"
      dpr={[1, 1.5]}
      camera={{ position: [0, 1.4, 7.2], fov: 42 }}
      gl={{ antialias: true, alpha: true }}
    >
      <SceneBody
        canvas={palette.canvas}
        accent={palette.accent}
        pink={palette.pink}
        orange={palette.orange}
        gold={palette.gold}
        ink={palette.ink}
        night={theme === "night"}
      />
    </Canvas>
  );
}

function SceneBody({
  canvas,
  accent,
  pink,
  orange,
  gold,
  ink,
  night,
}: {
  canvas: string;
  accent: string;
  pink: string;
  orange: string;
  gold: string;
  ink: string;
  night: boolean;
}) {
  const world = useRef<Group>(null);
  const dust = useRef<Points>(null);
  const particles = useMemo(() => particlePositions(), []);

  useFrame((state) => {
    const group = world.current;
    if (group === null) {
      return;
    }

    const hidden = typeof document !== "undefined" && document.hidden;
    if (hidden) {
      return;
    }

    const t = performance.now() / 1000;
    group.rotation.y = Math.sin(t * 0.12) * 0.08 + state.pointer.x * 0.12;
    group.rotation.x = state.pointer.y * 0.05;
    if (dust.current !== null) {
      dust.current.rotation.y = t * 0.02;
    }
  });

  return (
    <>
      <color attach="background" args={[canvas]} />
      <fog attach="fog" args={[canvas, 8, 18]} />
      <ambientLight intensity={night ? 0.35 : 0.7} />
      <directionalLight position={[4, 6, 2]} intensity={night ? 0.6 : 1.1} color={gold} />
      <pointLight position={[-3, 2, 2]} intensity={night ? 1.4 : 0.6} color={pink} />
      <pointLight position={[3, 1, -2]} intensity={night ? 1.2 : 0.5} color={accent} />
      <group ref={world}>
        <mesh rotation={[-Math.PI / 2, 0, 0]} position={[0, -1.2, 0]}>
          <circleGeometry args={[16, 48]} />
          <meshStandardMaterial color={night ? accent : orange} roughness={0.9} />
        </mesh>
        <Float speed={1.2} rotationIntensity={0.2} floatIntensity={0.6}>
          <mesh position={[2.4, 1.6, -3.2]}>
            <sphereGeometry args={[0.7, 32, 32]} />
            <meshStandardMaterial color={gold} emissive={orange} emissiveIntensity={night ? 1.4 : 0.8} />
          </mesh>
        </Float>
        <Building x={-3.2} h={2.2} color={ink} />
        <Building x={-2.1} h={3.1} color={accent} />
        <Building x={-0.8} h={1.7} color={pink} />
        <Building x={0.5} h={2.8} color={ink} />
        <Building x={1.7} h={2.1} color={orange} />
        <Building x={2.9} h={3.4} color={accent} />
        <Palm x={-4.1} />
        <Palm x={3.8} />
        <points ref={dust}>
          <bufferGeometry>
            <bufferAttribute attach="attributes-position" args={[particles, 3]} count={particles.length / 3} />
          </bufferGeometry>
          <pointsMaterial color={gold} size={0.045} sizeAttenuation />
        </points>
      </group>
    </>
  );
}

function Building({ x, h, color }: { x: number; h: number; color: string }) {
  return (
    <mesh position={[x, h / 2 - 1.2, -1.4]}>
      <boxGeometry args={[0.9, h, 0.9]} />
      <meshStandardMaterial color={color} roughness={0.45} metalness={0.15} />
    </mesh>
  );
}

function Palm({ x }: { x: number }) {
  return (
    <group position={[x, -1.2, 0.4]}>
      <mesh position={[0, 0.9, 0]}>
        <cylinderGeometry args={[0.07, 0.11, 1.8, 8]} />
        <meshStandardMaterial color={tokens.color.day.muted} />
      </mesh>
      <mesh position={[0, 1.85, 0]} rotation={[0.4, 0, 0.2]}>
        <coneGeometry args={[0.7, 0.35, 6]} />
        <meshStandardMaterial color={tokens.color.night.accent} />
      </mesh>
    </group>
  );
}

function particlePositions(): Float32Array {
  const values = new Float32Array(180);
  for (let index = 0; index < values.length; index += 3) {
    values[index] = (index * 17) % 11 - 5.5;
    values[index + 1] = ((index * 13) % 7) * 0.35;
    values[index + 2] = ((index * 7) % 9) - 4.5;
  }

  return values;
}
