export const tokens = {
  color: {
    day: {
      canvas: "#ffffff",
      ink: "#0d0e14",
      muted: "#2b2d38",
      surface: "#f6f7fa",
      accent: "#7a5cff",
      pink: "#ff2e7e",
      orange: "#ff8a3d",
      gold: "#ffc24d",
      shadow: "#5b3fd6",
    },
    night: {
      canvas: "#0b0c12",
      ink: "#eceef3",
      muted: "#c9ccd6",
      surface: "#12131c",
      accent: "#ad9bff",
      pink: "#ff7aa8",
      orange: "#ffa66b",
      gold: "#ffcf70",
      shadow: "#6d5cff",
    },
  },
  font: {
    family: "Inter",
    mono: "JetBrains Mono",
    size: {
      sm: 16,
      md: 18,
      lg: 22,
      xl: 32,
      display: 56,
    },
    weight: {
      regular: 400,
      medium: 500,
      bold: 700,
    },
  },
  space: {
    xs: 4,
    sm: 8,
    md: 12,
    lg: 16,
    xl: 24,
    xxl: 32,
    xxxl: 48,
  },
  radius: 16,
  duration: {
    fast: 150,
    base: 250,
    slow: 400,
  },
} as const;

export function tokenHexes(): string[] {
  return [...Object.values(tokens.color.day), ...Object.values(tokens.color.night)];
}
