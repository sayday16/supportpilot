import { loadEnv } from "vite";
import { defineConfig } from "vitest/config";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "DEMO_");

  return {
    server: {
      port: 5173,
      strictPort: true,
      host: true,
    },
    plugins: [
      {
        name: "demo-page",
        transformIndexHtml: (html: string) =>
          html
            .replace("__DEMO_SITE_KEY__", env.DEMO_SITE_KEY ?? "")
            .replace("__DEMO_API_URL__", env.DEMO_API_URL ?? "http://localhost:5271"),
      },
    ],
    build: {
      lib: {
        entry: "src/main.ts",
        name: "SupportPilotWidget",
        formats: ["iife"],
        fileName: () => "widget.js",
      },
    },
    test: {
      environment: "jsdom",
    },
  };
});
