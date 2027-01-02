import { hotelRoof, lobbyHeight } from "./hotelParts";
import { SceneAtom } from "./SceneAtom";
import { brandSpot, hotelFront, hotels, type Tone } from "./sceneLayout";
import { SceneLettering } from "./SceneLettering";
import { type ScenePalette } from "./scenePalette";

type RoofSign = { text: string; hotel: string; height: number; from: Tone; to: Tone };

const roofSigns: RoofSign[] = [
  { text: ".NET", hotel: "h3", height: 1.5, from: "accent", to: "pink" },
  { text: "C#", hotel: "h5", height: 2.3, from: "mint", to: "accent" },
];

export function SceneSculptures({ palette }: { palette: ScenePalette }) {
  const roofs = roofSigns.flatMap((sign) => {
    const hotel = hotels.find((item) => item.id === sign.hotel);
    if (hotel === undefined) {
      return [];
    }
    return (
      <SceneLettering
        key={sign.text}
        text={sign.text}
        height={sign.height}
        from={palette.tone[sign.from]}
        to={palette.tone[sign.to]}
        position={[hotelFront - 2, hotelRoof(hotel), hotel.z + 1.25]}
        turn={0.3}
        plinth={palette.trim}
      />
    );
  });
  const names = hotels.map((hotel) => (
    <SceneLettering
      key={hotel.id}
      text={hotel.name}
      height={0.5}
      from={palette.tone[hotel.neon]}
      to={palette.tone[hotel.neon]}
      position={[hotelFront + 0.85, lobbyHeight + 0.06, hotel.z]}
      turn={Math.PI / 2}
    />
  ));

  return (
    <group>
      {roofs}
      {names}
      <SceneLettering
        text="JJDevHub"
        height={0.56}
        from={palette.tone.pink}
        to={palette.tone.accent}
        position={[brandSpot.x, 0, brandSpot.z]}
        turn={brandSpot.turn}
        plinth={palette.trim}
      />
      <SceneAtom palette={palette} />
    </group>
  );
}
