# Build runtime image
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

# Build inside a project-specific directory to avoid copying the entire repo
# into /src which can cause permission issues when publish tries to write
# output files. Copy only the API project files and restore/publish from
# /src/API.
WORKDIR /src/API

# copy csproj and restore
COPY API/*.csproj ./
RUN dotnet restore "API.csproj"

# copy only API source files and publish
COPY API/. ./
RUN dotnet publish "API.csproj" -c Release -o /app/publish --no-restore

# final image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# install native libraries required for System.Drawing on Linux
RUN apt-get update \
 && apt-get install -y --no-install-recommends libgdiplus libc6-dev libx11-6 \
 && rm -rf /var/lib/apt/lists/*

RUN ln -s /usr/lib/libgdiplus.so /usr/lib/libgdiplus.so.0 || true

# copy publish output
COPY --from=build /app/publish ./publish

# copy source to allow dotnet ef to run (needs project files)
COPY . /src

# environment for SQL Server trust cert
ENV ASPNETCORE_URLS=http://+:5000
ENV DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 5000

# copy entrypoint and make executable
# entrypoint.sh lives inside the API/ folder in the repo root, and the
# build context in docker-compose is the repository root. Use the
# relative path from the build context so COPY can find the file.
# copy entrypoint, normalize line endings and make executable
# ensure any Windows CRLF are removed so the shebang is valid in Linux
COPY API/entrypoint.sh /entrypoint.sh
RUN sed -i 's/\r$//' /entrypoint.sh && chmod +x /entrypoint.sh

ENTRYPOINT ["/entrypoint.sh"]
