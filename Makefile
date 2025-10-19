.PHONY: help build up down re logs migrate
.PHONY: test-docker

COMPOSE=docker compose
SERVICE=api

help:
	@echo "Make targets:"
	@echo "  build        Rebuild the \"api\" image (no cache)"
	@echo "  up           Rebuild image then start containers (detached)"
	@echo "  down         Stop and remove containers"
	@echo "  re           Rebuild api image and restart the api service"
	@echo "  logs         Follow logs for the api service"
	@echo "  migrate      Run dotnet ef database update inside the api container"

build:
	@echo "Rebuilding image for '$(SERVICE)' (no cache)..."
	$(COMPOSE) build --no-cache $(SERVICE)

up: build
	@echo "Starting services (detached)..."
	$(COMPOSE) up -d --remove-orphans

down:
	@echo "Stopping and removing services..."
	$(COMPOSE) down

re: build
	@echo "Restarting service $(SERVICE)"
	$(COMPOSE) up -d --no-deps --build $(SERVICE)

logs:
	$(COMPOSE) logs -f --tail=200 $(SERVICE)

migrate:
	@echo "Running migrations inside $(SERVICE) container..."
	$(COMPOSE) exec $(SERVICE) bash -lc "cd /src/API && dotnet ef database update" || \
		echo "Failed to run migrations; ensure container is running and dotnet-ef is installed"

test-docker:
	@echo "Building api image (no cache) for tests..."
	$(COMPOSE) build --no-cache $(SERVICE)
	@echo "Running tests inside a temporary api container..."
	# Run dotnet test inside the container; the Dockerfile copies the repo to /src
	# Don't map service ports (avoids port binding conflicts) and override entrypoint
	$(COMPOSE) run --rm --entrypoint "" $(SERVICE) bash -lc "cd /src && dotnet test Tests/API.Tests.csproj --logger 'console;verbosity=minimal'"
