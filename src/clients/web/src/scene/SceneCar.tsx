import { useRef } from "react";
import { useFrame } from "@react-three/fiber";
import { type Group } from "three";
import { carBody, carCabin } from "./sceneGeometry";
import { carPlace, type Car } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";

const wheels = [
  { id: "front-left", x: 0.58, z: 0.36 },
  { id: "front-right", x: 0.58, z: -0.36 },
  { id: "rear-left", x: -0.58, z: 0.36 },
  { id: "rear-right", x: -0.58, z: -0.36 },
];

export function SceneCar({ car, palette }: { car: Car; palette: ScenePalette }) {
  const group = useRef<Group>(null);
  const heading = car.lane === "away" ? Math.PI / 2 : -Math.PI / 2;
  const tyres = wheels.map((wheel) => (
    <mesh key={wheel.id} position={[wheel.x, 0.19, wheel.z]} rotation={[Math.PI / 2, 0, 0]}>
      <cylinderGeometry args={[0.19, 0.19, 0.13, 14]} />
      <meshLambertMaterial color={palette.rubber} />
    </mesh>
  ));

  useFrame(({ clock }) => {
    const place = carPlace(car, clock.elapsedTime);
    group.current?.position.set(place.x, 0.02, place.z);
  });

  return (
    <group ref={group} rotation={[0, heading, 0]}>
      <mesh geometry={carBody} castShadow>
        <meshLambertMaterial color={palette.tone[car.tone]} />
      </mesh>
      <mesh geometry={carCabin} castShadow>
        <meshLambertMaterial color={palette.glass} />
      </mesh>
      <mesh position={[-0.19, 0.8, 0]}>
        <boxGeometry args={[0.42, 0.04, 0.56]} />
        <meshLambertMaterial color={palette.tone[car.tone]} />
      </mesh>
      <mesh position={[0, 0.27, 0]}>
        <boxGeometry args={[1.98, 0.05, 0.84]} />
        <meshLambertMaterial color={palette.trim} />
      </mesh>
      {tyres}
      <mesh position={[0.97, 0.36, 0]}>
        <boxGeometry args={[0.06, 0.07, 0.7]} />
        <meshBasicMaterial color={palette.lit} />
      </mesh>
      <mesh position={[-1, 0.4, 0]}>
        <boxGeometry args={[0.06, 0.08, 0.7]} />
        <meshBasicMaterial color={palette.tone.pink} />
      </mesh>
    </group>
  );
}
