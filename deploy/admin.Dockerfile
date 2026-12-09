# syntax=docker/dockerfile:1
# The admin panel: a static build served by nginx, which also proxies /api to the API container.
# Build from the repository root: docker build -f deploy/admin.Dockerfile .

FROM node:24-alpine AS build
WORKDIR /repo
RUN corepack enable

# Install from the manifests only, so the layer is reused until a dependency changes.
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml .npmrc ./
COPY apps/admin/package.json apps/admin/
COPY packages/api-client/package.json packages/api-client/
COPY packages/config/package.json packages/config/
RUN --mount=type=cache,id=pnpm,target=/root/.local/share/pnpm/store \
    pnpm install --frozen-lockfile --filter @bridle/admin...

COPY packages packages
COPY apps/admin apps/admin
RUN pnpm --filter @bridle/admin run build

FROM nginx:1.31-alpine AS runtime
COPY deploy/nginx/admin.conf /etc/nginx/conf.d/default.conf
COPY deploy/nginx/security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /repo/apps/admin/dist /usr/share/nginx/html
EXPOSE 80
HEALTHCHECK --interval=10s --timeout=3s --retries=5 CMD wget -q -O /dev/null http://127.0.0.1/healthz || exit 1
