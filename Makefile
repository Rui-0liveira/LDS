.PHONY: help build up down re logs migrate test ci clean-logs

COMPOSE=docker compose
SERVICE=api

help:
	@echo "Make targets:"
	@echo "  build        Rebuild the \"api\" image (no cache)"
	@echo "  up           Rebuild image then start containers (detached)"
	@echo "  down         Stop and remove containers"
	@echo "  re           Rebuild api image and restart the api service"
	@echo "  clean-logs   Remove test logs, TestResults and coverage artifacts"
	@echo "  logs         Follow logs for the api service"
	@echo "  migrate      Run dotnet ef database update inside the api container"
	@echo "  test      	  Run tests"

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

test:
	@echo "Building api image (no cache) for tests..."
	$(COMPOSE) build --no-cache $(SERVICE)
	@echo "Running tests inside a temporary api container..."
	# Run dotnet test inside the container; the Dockerfile copies the repo to /src
clean-logs:
	@echo "Removing test logs, TestResults and coverage files (safe)"
	-@rm -rf TestResults
	-@rm -f *.log
	-@rm -f test-results.trx
	-@find . -type f \( -name 'coverage.*.xml' -o -name 'coverage.cobertura.xml' -o -name '*.coverage' -o -name 'integration_test_run.log' \) -print -delete || true
	@echo "Done."
	# Don't map service ports (avoids port binding conflicts) and override entrypoint
	$(COMPOSE) run --rm --entrypoint "" $(SERVICE) bash -lc "cd /src && dotnet test Tests/API.Tests.csproj --logger 'console;verbosity=minimal'"

ci:
	@echo "Building api image using Dockerfile and running tests inside it (CI target)..."
	# Build image using the Dockerfile at API/Dockerfile
	docker build -f API/Dockerfile -t lds-api:ci .
	# Run tests inside the image but keep container so we can copy artifacts
	# create container (keep it so we can copy artifacts), start and run tests
	CONTAINER_ID=$$(docker create lds-api:ci /bin/sh -c 'sleep infinity'); \
	docker start $$CONTAINER_ID; \
	docker exec $$CONTAINER_ID bash -lc "cd /src && dotnet test Tests/API.Tests.csproj --logger 'trx;LogFileName=test-results.trx'"; \
	TEST_EXIT_CODE=$$?; \
	# copy test results if present
	docker cp $$CONTAINER_ID:/src/test-results.trx ./test-results.trx || true; \
	# cleanup container
	docker rm -f $$CONTAINER_ID || true; \
	# propagate test exit code
	[ $$TEST_EXIT_CODE -eq 0 ] || (echo "Tests failed with exit code $$TEST_EXIT_CODE" && exit $$TEST_EXIT_CODE)
