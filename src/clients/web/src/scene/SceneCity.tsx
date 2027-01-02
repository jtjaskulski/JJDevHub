import { useMemo } from "react";
import { hotelParts } from "./hotelParts";
import { SceneBoxes } from "./SceneBoxes";
import { hotels, towers } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { joinParts } from "./sceneParts";
import { streetParts } from "./streetParts";
import { towerParts } from "./towerParts";

export function SceneCity({ palette }: { palette: ScenePalette }) {
  const city = useMemo(
    () =>
      joinParts([
        streetParts(palette),
        ...hotels.map((hotel) => hotelParts(hotel, palette)),
        ...towers.map((tower) => towerParts(tower, palette)),
      ]),
    [palette],
  );

  return (
    <group>
      <SceneBoxes boxes={city.solid} />
      <SceneBoxes boxes={city.glow} glow />
    </group>
  );
}
