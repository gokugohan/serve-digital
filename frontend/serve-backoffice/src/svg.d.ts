// SVG files are imported as React components via @svgr/webpack (see next.config.ts).
declare module "*.svg" {
  import type * as React from "react";
  const Component: React.FC<React.SVGProps<SVGSVGElement> & { title?: string }>;
  export default Component;
}
