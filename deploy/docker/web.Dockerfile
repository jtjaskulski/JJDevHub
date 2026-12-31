# syntax=docker/dockerfile:1
ARG WEB_VERSION=web-v0.0.0
FROM node:22.14.0-bookworm-slim AS build
ARG WEB_VERSION
WORKDIR /work
RUN corepack enable && corepack prepare pnpm@10.34.10 --activate
COPY src/clients/package.json src/clients/pnpm-lock.yaml src/clients/pnpm-workspace.yaml src/clients/
COPY src/clients/shared src/clients/shared
COPY src/clients/web src/clients/web
WORKDIR /work/src/clients
RUN pnpm install --frozen-lockfile
WORKDIR /work/src/clients/web
ENV VITE_WEB_VERSION=${WEB_VERSION}
ENV VITE_API_BASE=
RUN pnpm exec vite build
FROM nginx/nginx-unprivileged:1.31.11-alpine AS final
USER root
RUN apk upgrade --no-cache
COPY deploy/docker/web.nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /work/src/clients/web/dist /usr/share/nginx/html
USER 101
EXPOSE 8080
