import { boats, cars } from "./sceneLayout";
import { type ScenePalette } from "./scenePalette";
import { SceneBoat } from "./SceneBoat";
import { SceneCar } from "./SceneCar";

export function SceneTraffic({ palette }: { palette: ScenePalette }) {
  const fleet = boats.map((boat) => <SceneBoat key={boat.id} boat={boat} palette={palette} />);
  const street = cars.map((car) => <SceneCar key={car.id} car={car} palette={palette} />);
  return (
    <group>
      {fleet}
      {street}
    </group>
  );
}
