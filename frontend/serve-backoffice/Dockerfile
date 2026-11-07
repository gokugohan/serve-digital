# Build context: frontend/serve-backoffice
#   docker build -t hchebre/serve-digital-backoffice frontend/serve-backoffice
FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# The API rewrite target is baked in at build time (next.config.ts rewrites).
ARG SERVE_API_ORIGIN=http://serve-api:8080
ENV SERVE_API_ORIGIN=$SERVE_API_ORIGIN NEXT_TELEMETRY_DISABLED=1
RUN npm run build && npm prune --omit=dev

FROM node:22-alpine
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1
COPY --from=build --chown=node:node /app/package.json ./
COPY --from=build --chown=node:node /app/node_modules ./node_modules
COPY --from=build --chown=node:node /app/.next ./.next
COPY --from=build --chown=node:node /app/public ./public
COPY --from=build --chown=node:node /app/next.config.ts ./
USER node
EXPOSE 3100
CMD ["npm", "start"]
