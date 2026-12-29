import type { MetadataRoute } from "next";

// The back office is for SERVE staff only: no crawler, search engine or AI, may index any of it.
export default function robots(): MetadataRoute.Robots {
  return { rules: [{ userAgent: "*", disallow: "/" }] };
}
