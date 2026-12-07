# syntax=docker/dockerfile:1
# SPA image (S-01-09): the Angular build served by unprivileged nginx. One image for every stamp: config.json and
# the Content-Security-Policy are written at container start from API_BASE_URL, TM_REGION and TM_ENVIRONMENT.
FROM node:22-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY . .
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.31-alpine
COPY --from=build /src/dist/web/browser /usr/share/nginx/html
COPY docker/default.conf.template docker/security-headers.inc.template /etc/nginx/templates/
COPY --chmod=755 docker/05-taskmanager-config.sh /docker-entrypoint.d/
USER root
# The start script rewrites config.json; nothing else in the web root is writable.
RUN rm -f /etc/nginx/conf.d/default.conf && chown 101:101 /usr/share/nginx/html/config.json
USER 101
EXPOSE 8080
