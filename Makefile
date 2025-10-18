.PHONY: help build up down re logs migrate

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
