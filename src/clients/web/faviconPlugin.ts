import type { Plugin } from "vite";
import { tokens } from "../shared/theme/tokens.ts";
import { markSvg } from "./src/brandMark.ts";

const fileName = "favicon.svg";

export function faviconPlugin(): Plugin {
  const palette = tokens.color.day;
  const source = markSvg({ top: palette.gold, middle: palette.pink, bottom: palette.accent });
  return {
    name: "jjdevhub-favicon",
    configureServer(server) {
      server.middlewares.use(`/${fileName}`, (_request, response) => {
        response.setHeader("Content-Type", "image/svg+xml");
        response.end(source);
      });
    },
    generateBundle() {
      this.emitFile({ type: "asset", fileName, source });
    },
    transformIndexHtml: {
      order: "post",
      handler: () => [
        { tag: "link", attrs: { rel: "icon", type: "image/svg+xml", href: `/${fileName}` }, injectTo: "head" },
      ],
    },
  };
}
