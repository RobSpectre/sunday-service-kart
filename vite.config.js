import { attachRooms } from "./rooms.mjs";
import { defineConfig } from "vite";
export default defineConfig(({ mode }) => ({
  base: "./",
  plugins: [
    {
      name: "kart-rooms",
      configureServer(server) {
        if (server.httpServer) attachRooms(server.httpServer);
      },
    },
  ],
  build: {
    // The offline release embeds the album. Pages fetches one track at a time.
    assetsInlineLimit: (file, bytes) =>
      (mode !== "pages" && file.endsWith(".mp3")) || bytes.length < 100000,
    modulePreload: false,
    outDir: mode === "pages" ? "dist-pages" : "dist",
  },
}));
