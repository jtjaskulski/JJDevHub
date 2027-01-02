import { type ScenePalette } from "./scenePalette";

export function SceneLights({ palette }: { palette: ScenePalette }) {
  return (
    <>
      <hemisphereLight args={[palette.skyMid, palette.sand, palette.night ? 2.6 : 1.9]} />
      <ambientLight intensity={palette.night ? 0.9 : 0.7} />
      <directionalLight
        position={[20, 17, 12]}
        color={palette.sun}
        intensity={palette.night ? 0.9 : 2.1}
        castShadow
        shadow-mapSize={[2048, 2048]}
        shadow-bias={-0.0006}
        shadow-normalBias={0.04}
        shadow-camera-left={-32}
        shadow-camera-right={32}
        shadow-camera-top={24}
        shadow-camera-bottom={-24}
        shadow-camera-far={90}
      />
    </>
  );
}
