# Multi-stage Dockerfile to build Angular app and serve with nginx
FROM node:18 AS build

WORKDIR /app

# Copy package files first for dependency install
COPY package.json package-lock.json* ./

# Install dependencies
RUN npm install --legacy-peer-deps

# Copy source and build
COPY . /app
RUN npm run build --if-present

FROM nginx:alpine
COPY --from=build /app/dist/backoffice /usr/share/nginx/html
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
