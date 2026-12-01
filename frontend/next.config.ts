import type { NextConfig } from "next";

const basePath = "/Sejily";

const nextConfig: NextConfig = {
  output: "export",
  basePath,
  trailingSlash: true,
  images: { unoptimized: true },

  // Makes the basePath available to client code (client.ts and the push service worker registration).
  env: { NEXT_PUBLIC_BASE_PATH: basePath },

  turbopack: {
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;