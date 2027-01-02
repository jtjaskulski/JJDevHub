import { expect, it } from "vitest";
import { hotelParts } from "./hotelParts";
import { boats, carLength, carPlace, cars, hotelFront, hotels, palms, roadHalf, shoreX, towers } from "./sceneLayout";
import { scenePalette } from "./scenePalette";
import { towerParts } from "./towerParts";

const palette = scenePalette("night");

it("cars_never_overlap", () => {
  for (let time = 0; time < 300; time += 0.25) {
    const places = cars.map((car) => carPlace(car, time));
    places.forEach((place, index) => {
      for (const other of places.slice(index + 1)) {
        const apart = Math.abs(place.x - other.x) > 1 || Math.abs(place.z - other.z) > carLength * 1.5;
        expect(apart, `t=${time}`).toBe(true);
      }
    });
  }
});

it("nothing_stands_on_the_road", () => {
  for (const tower of towers) {
    expect(Math.abs(tower.x) - tower.w / 2, tower.id).toBeGreaterThan(roadHalf + 1);
  }
  for (const palm of palms) {
    expect(Math.abs(palm.x), palm.id).toBeGreaterThan(roadHalf);
  }
  expect(hotelFront).toBeLessThan(-roadHalf);
});

it("tower_parts_rest_on_each_other", () => {
  for (const tower of towers) {
    const core = towerParts(tower, palette).solid.filter((box) => box.x === tower.x && box.z === tower.z);
    for (const box of core) {
      const bottom = box.y - box.h / 2;
      const held = bottom < 0.01 || core.some((other) => other !== box && other.y + other.h / 2 >= bottom - 0.01 && other.y < box.y);
      expect(held, tower.id).toBe(true);
    }
  }
});

it("hotels_do_not_run_into_each_other", () => {
  const ordered = [...hotels].sort((left, right) => right.z - left.z);
  ordered.slice(1).forEach((hotel, index) => {
    const front = ordered[index];
    expect(front.z - front.width / 2, hotel.id).toBeGreaterThan(hotel.z + hotel.width / 2);
  });
  expect(hotels.every((hotel) => hotelParts(hotel, palette).glow.length > 0)).toBe(true);
});

it("boats_stay_on_the_water", () => {
  for (const boat of boats) {
    expect(boat.x - 2 - boat.scale * 1.2, boat.id).toBeGreaterThan(shoreX + 1);
  }
});
