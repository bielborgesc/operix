FROM node:22.22.1-alpine3.22 AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
# Empty: the app calls /api on its own origin (nginx below, or the reverse proxy in front of it).
ARG VITE_API_URL=""
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

# nginx that runs as an unprivileged user and listens on 8080.
FROM nginxinc/nginx-unprivileged:1.30.0-alpine
COPY --from=build /app/dist /usr/share/nginx/html
# Rendered by the image's entrypoint (envsubst) into conf.d/default.conf at start.
COPY nginx.conf /etc/nginx/templates/default.conf.template
# Where /api is forwarded to, the DNS server that resolves it (Docker's own by default) and the
# HTTPS proxy in front of nginx. The loopback default trusts no proxy: set TRUSTED_PROXY in production.
ENV API_UPSTREAM=operix-api:8080 \
    NGINX_RESOLVER=127.0.0.11 \
    TRUSTED_PROXY=127.0.0.1
EXPOSE 8080
# busybox wget ships with alpine: nothing extra installed.
HEALTHCHECK --interval=15s --timeout=5s --retries=5 \
  CMD wget -q --spider http://127.0.0.1:8080/ || exit 1
