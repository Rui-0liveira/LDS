# Multi-stage Dockerfile to build Flutter web app and serve with nginx
FROM ghcr.io/cirruslabs/flutter:stable AS build

WORKDIR /app

# Copy project files and fetch packages
COPY . /app
RUN flutter pub get

# Build web release
RUN flutter build web --release

# Serve with nginx
FROM nginx:alpine
COPY --from=build /app/build/web /usr/share/nginx/html
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
