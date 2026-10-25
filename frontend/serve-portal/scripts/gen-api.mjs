// Regenerates src/lib/api/schema.d.ts from the running API's OpenAPI document.
// Usage: npm run gen:api   (API must be running; override with SERVE_API_ORIGIN)
import { execFileSync } from "node:child_process";

const origin = process.env.SERVE_API_ORIGIN ?? "http://localhost:5000";

execFileSync(
  process.execPath,
  [
    "node_modules/openapi-typescript/bin/cli.js",
    `${origin}/openapi/v1.json`,
    "-o",
    "src/lib/api/schema.d.ts",
  ],
  { stdio: "inherit" },
);
