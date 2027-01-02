import { useLayoutEffect, useRef } from "react";
import { useFrame } from "@react-three/fiber";
import { DoubleSide, Object3D, type InstancedMesh } from "three";
import { palmCrown, palmTrunk, trunkBend } from "./sceneGeometry";
import { palms } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";

const girth = 1.15;
const holder = new Object3D();

export function ScenePalms({ palette }: { palette: ScenePalette }) {
  const trunks = useRef<InstancedMesh>(null);
  const crowns = useRef<InstancedMesh>(null);

  useLayoutEffect(() => {
    const mesh = trunks.current;
    if (mesh === null) {
      return;
    }

    palms.forEach((palm, index) => {
      holder.position.set(palm.x, 0, palm.z);
      holder.rotation.set(0, palm.turn, 0);
      holder.scale.set(girth, palm.h, girth);
      holder.updateMatrix();
      mesh.setMatrixAt(index, holder.matrix);
    });
    mesh.instanceMatrix.needsUpdate = true;
  }, []);

  useFrame(({ clock }) => {
    const mesh = crowns.current;
    if (mesh === null) {
      return;
    }

    const reach = trunkBend(1) * girth;
    palms.forEach((palm, index) => {
      const sway = Math.sin(clock.elapsedTime * 0.9 + palm.turn * 3) * 0.045;
      holder.position.set(palm.x + Math.cos(palm.turn) * reach, palm.h - 0.05, palm.z - Math.sin(palm.turn) * reach);
      holder.rotation.set(sway, palm.turn, sway * 1.4);
      holder.scale.setScalar(palm.h / 4.6);
      holder.updateMatrix();
      mesh.setMatrixAt(index, holder.matrix);
    });
    mesh.instanceMatrix.needsUpdate = true;
  });

  return (
    <group>
      <instancedMesh ref={trunks} args={[palmTrunk, undefined, palms.length]} castShadow frustumCulled={false}>
        <meshLambertMaterial color={palette.trunk} />
      </instancedMesh>
      <instancedMesh ref={crowns} args={[palmCrown, undefined, palms.length]} castShadow frustumCulled={false}>
        <meshLambertMaterial color={palette.leaf} side={DoubleSide} />
      </instancedMesh>
    </group>
  );
}
