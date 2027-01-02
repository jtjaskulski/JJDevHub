import { useMemo, useRef, useSyncExternalStore } from "react";
import { Canvas } from "@react-three/fiber";
import { useInView } from "motion/react";
import { scenePalette } from "./scene/scenePalette";
import { SceneWorld } from "./scene/SceneWorld";
import { currentTheme, subscribeTheme } from "./theme";
import { prefersLightScene } from "./webgl";

export function HomeScene() {
  const theme = useSyncExternalStore(subscribeTheme, currentTheme, currentTheme);
  const stage = useRef<HTMLDivElement>(null);
  const visible = useInView(stage);
  const palette = useMemo(() => scenePalette(theme), [theme]);
  const detailed = useMemo(() => !prefersLightScene(), []);

  return (
    <div ref={stage} className="hero-scene">
      <Canvas
        flat
        shadows={detailed ? "percentage" : false}
        dpr={detailed ? [1, 1.75] : [1, 1.5]}
        frameloop={visible ? "always" : "never"}
        camera={{ near: 0.5, far: 400 }}
      >
        <SceneWorld palette={palette} detailed={detailed} />
      </Canvas>
    </div>
  );
}
