import { expect, it } from "vitest";
import { traceLoops } from "./letteringGeometry";

it("trace_finds_the_outline_and_the_hole_of_a_letter", () => {
  const side = 24;
  const data = new Uint8ClampedArray(side * side * 4);
  for (let y = 0; y < side; y += 1) {
    for (let x = 0; x < side; x += 1) {
      const outer = x >= 4 && x < 20 && y >= 4 && y < 20;
      const inner = x >= 9 && x < 15 && y >= 9 && y < 15;
      data[(y * side + x) * 4 + 3] = outer && !inner ? 255 : 0;
    }
  }

  const areas = traceLoops({ data, width: side, height: side }).map((loop) => loop.area);
  expect(areas).toHaveLength(2);
  expect(Math.max(...areas)).toBeGreaterThan(240);
  expect(Math.min(...areas)).toBeLessThan(-30);
});
