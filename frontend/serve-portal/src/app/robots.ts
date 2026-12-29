import type { MetadataRoute } from "next";

// AI crawlers and dataset builders: kept out of the whole portal (the design and the public
// register must not be harvested). Search engines may index the public pages so people can find
// the portal, but never the API or the signed-in area.
// This is a request honoured by the large AI companies, not an enforcement: the API's
// "public-lookup" rate limit is what slows anyone who ignores it.
const AI_CRAWLERS = [
  "GPTBot", "ChatGPT-User", "OAI-SearchBot",
  "ClaudeBot", "Claude-User", "Claude-SearchBot", "anthropic-ai",
  "Google-Extended", "Applebot-Extended", "CCBot",
  "PerplexityBot", "Perplexity-User", "Bytespider",
  "meta-externalagent", "meta-externalfetcher", "FacebookBot",
  "Amazonbot", "cohere-ai", "cohere-training-data-crawler", "Diffbot",
  "YouBot", "DuckAssistBot", "MistralAI-User", "AI2Bot", "Timpibot", "omgili", "ImagesiftBot",
];

export default function robots(): MetadataRoute.Robots {
  return {
    rules: [
      { userAgent: AI_CRAWLERS, disallow: "/" },
      {
        userAgent: "*",
        allow: "/",
        disallow: ["/api/", "/applications", "/businesses", "/names", "/notifications"],
      },
    ],
  };
}
