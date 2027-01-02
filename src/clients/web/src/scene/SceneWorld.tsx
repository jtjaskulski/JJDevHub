import { SceneCamera } from "./SceneCamera";
import { SceneCity } from "./SceneCity";
import { SceneLights } from "./SceneLights";
import { SceneOcean } from "./SceneOcean";
import { ScenePalms } from "./ScenePalms";
import { type ScenePalette } from "./scenePalette";
import { SceneRoad } from "./SceneRoad";
import { SceneSculptures } from "./SceneSculptures";
import { SceneSky } from "./SceneSky";
import { SceneTraffic } from "./SceneTraffic";
import { SceneUmbrellas } from "./SceneUmbrellas";

export function SceneWorld({ palette, detailed }: { palette: ScenePalette; detailed: boolean }) {
  return (
    <>
      <fog attach="fog" args={[palette.skyHorizon, 34, 120]} />
      <SceneCamera />
      <SceneLights palette={palette} />
      <SceneSky palette={palette} />
      <SceneOcean palette={palette} />
      <SceneRoad palette={palette} detailed={detailed} />
      <SceneCity palette={palette} />
      <SceneUmbrellas palette={palette} />
      <ScenePalms palette={palette} />
      <SceneSculptures palette={palette} />
      <SceneTraffic palette={palette} />
    </>
  );
}
