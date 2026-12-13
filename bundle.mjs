import { readFileSync, writeFileSync, readdirSync } from "node:fs";
let html = readFileSync("dist/index.html", "utf8");
const credits = readFileSync("dist/credits.txt", "utf8")
  .replaceAll("&", "&amp;")
  .replaceAll("<", "&lt;");
html = html.replace(
  "</body>",
  () => '<pre hidden id="credits">' + credits + "</pre></body>",
);
const read = (ext) =>
  readFileSync(
    "dist/assets/" + readdirSync("dist/assets").find((f) => f.endsWith(ext)),
    "utf8",
  );
html = html
  .replace(/<script[^>]*><\/script>/, "")
  .replace(
    /<link rel="stylesheet"[^>]+>/,
    () => "<style>" + read(".css") + "</style>",
  );
html = html.replace(
  "</body>",
  () =>
    '<script type="module">' +
    read(".js").replace(/<\/script/gi, "<\\/script") +
    "</script></body>",
);
writeFileSync("Sunday Service Kart.html", html);
