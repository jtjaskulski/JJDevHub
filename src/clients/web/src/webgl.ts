export function canUseWebGl(): boolean {
  if (typeof document === "undefined") {
    return false;
  }

  if (typeof navigator !== "undefined" && navigator.userAgent.includes("jsdom")) {
    return false;
  }

  try {
    const canvas = document.createElement("canvas");
    const webgl2 = canvas.getContext("webgl2");
    if (webgl2 !== null) {
      return true;
    }

    return canvas.getContext("webgl") !== null;
  } catch (error) {
    if (error instanceof Error) {
      return false;
    }

    return false;
  }
}

export function prefersLightScene(): boolean {
  return window.matchMedia("(max-width: 800px), (pointer: coarse)").matches;
}

export function prefersReducedMotion(): boolean {
  if (typeof window.matchMedia !== "function") {
    return false;
  }

  return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
}
