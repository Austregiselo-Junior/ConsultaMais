# Imagem "web": compila o Angular e entrega os arquivos pelo Caddy, que também faz o HTTPS
# e repassa /api para a API (ver Caddyfile). É o ÚNICO container exposto para a internet.
FROM node:22-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM caddy:2.10-alpine
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/dist/front/browser /srv
