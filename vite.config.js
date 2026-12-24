import { defineConfig } from "vite";
export default defineConfig(({ mode }) => ({
  base: "./",
  build: {
    // Both builds include the same art. The standalone page needs no external requests.
    assetsInlineLimit: 6000000,
    modulePreload: false,
    outDir: mode === "pages" ? "dist-pages" : "dist",
  },
}));
