# syntax=docker/dockerfile:1

ARG APP_WORKSPACE

FROM node:22-alpine AS build
ARG APP_WORKSPACE
ARG VITE_API_BASE_URL=""
ARG VITE_CLINIC_TENANT_ID=""
ARG VITE_PUBLIC_TENANT_ID=""
ARG VITE_REALTIME_HUB_URL=""

ENV VITE_API_BASE_URL=${VITE_API_BASE_URL} \
    VITE_CLINIC_TENANT_ID=${VITE_CLINIC_TENANT_ID} \
    VITE_PUBLIC_TENANT_ID=${VITE_PUBLIC_TENANT_ID} \
    VITE_REALTIME_HUB_URL=${VITE_REALTIME_HUB_URL}

WORKDIR /src

COPY frontend/package.json frontend/package-lock.json frontend/tsconfig.base.json ./
COPY frontend/packages/ ./packages/
COPY frontend/apps/ ./apps/

RUN set -eux; \
    test -n "${APP_WORKSPACE}"; \
    npm ci; \
    npm --workspace "${APP_WORKSPACE}" run build; \
    APP_DIR="${APP_WORKSPACE#@clinic-saas/}"; \
    test -d "/src/apps/${APP_DIR}/dist"; \
    mkdir -p /out; \
    cp -r "/src/apps/${APP_DIR}/dist" /out/dist

FROM nginx:1.27-alpine AS final

COPY --from=build /out/dist /usr/share/nginx/html
COPY infrastructure/docker/nginx/spa.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD wget -qO- http://127.0.0.1/healthz >/dev/null || exit 1

CMD ["nginx", "-g", "daemon off;"]
