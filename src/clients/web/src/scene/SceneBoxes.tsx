import { useLayoutEffect, useRef } from "react";
import { Color, Object3D, type InstancedMesh } from "three";
import { type SceneBox } from "./sceneParts";

export function SceneBoxes({ boxes, glow = false }: { boxes: SceneBox[]; glow?: boolean }) {
  const mesh = useRef<InstancedMesh>(null);

  useLayoutEffect(() => {
    const instance = mesh.current;
    if (instance === null) {
      return;
    }

    const holder = new Object3D();
    const color = new Color();
    boxes.forEach((box, index) => {
      holder.position.set(box.x, box.y, box.z);
      holder.rotation.set(box.tilt ?? 0, 0, 0);
      holder.scale.set(box.w, box.h, box.d);
      holder.updateMatrix();
      instance.setMatrixAt(index, holder.matrix);
      instance.setColorAt(index, color.set(box.color));
    });
    instance.instanceMatrix.needsUpdate = true;
    if (instance.instanceColor !== null) {
      instance.instanceColor.needsUpdate = true;
    }
  }, [boxes]);

  return (
    <instancedMesh
      key={boxes.length}
      ref={mesh}
      args={[undefined, undefined, boxes.length]}
      castShadow={!glow}
      receiveShadow={!glow}
      frustumCulled={false}
    >
      <boxGeometry />
      {glow ? <meshBasicMaterial /> : <meshLambertMaterial />}
    </instancedMesh>
  );
}
