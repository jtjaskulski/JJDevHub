import { useEffect, useMemo } from "react";
import { letteringGeometry } from "./letteringGeometry";

type SceneLetteringProps = {
  text: string;
  height: number;
  from: string;
  to: string;
  position: [number, number, number];
  turn?: number;
  plinth?: string;
};

export function SceneLettering({ text, height, from, to, position, turn = 0, plinth }: SceneLetteringProps) {
  const lettering = useMemo(() => letteringGeometry(text, from, to), [text, from, to]);
  const base = plinth === undefined ? 0 : height * 0.2;

  useEffect(() => {
    return () => {
      lettering.geometry.dispose();
    };
  }, [lettering]);

  return (
    <group position={position} rotation={[0, turn, 0]}>
      {plinth === undefined ? null : (
        <mesh position={[0, base / 2, height * 0.12]} castShadow receiveShadow>
          <boxGeometry args={[lettering.width * height * 1.05, base, height * 0.6]} />
          <meshLambertMaterial color={plinth} />
        </mesh>
      )}
      <mesh geometry={lettering.geometry} position={[0, base, 0]} scale={height} castShadow>
        <meshBasicMaterial attach="material-0" vertexColors />
        <meshLambertMaterial attach="material-1" vertexColors color={[0.5, 0.45, 0.6]} />
      </mesh>
    </group>
  );
}
