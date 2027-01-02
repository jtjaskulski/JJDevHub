import { useRef } from "react";
import { useFrame } from "@react-three/fiber";
import { MathUtils, PerspectiveCamera } from "three";
import { sceneShot } from "./sceneLayout";

export function SceneCamera() {
  const sway = useRef({ x: 0, y: 0 });

  useFrame(({ camera, clock, pointer, size }, delta) => {
    const shot = sceneShot(size.width / size.height);
    const offset = sway.current;
    offset.x = MathUtils.damp(offset.x, pointer.x, 2.5, delta);
    offset.y = MathUtils.damp(offset.y, pointer.y, 2.5, delta);
    const drift = Math.sin(clock.elapsedTime * 0.12) * 0.3;
    camera.position.set(shot.x + drift + offset.x * 0.4, shot.y + offset.y * 0.2, shot.z);
    camera.lookAt(shot.lookX, shot.lookY, shot.lookZ);
    if (camera instanceof PerspectiveCamera && camera.fov !== shot.fov) {
      camera.fov = shot.fov;
      camera.updateProjectionMatrix();
    }
  });

  return null;
}
