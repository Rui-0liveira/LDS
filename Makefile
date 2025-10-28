.PHONY: help build up down re logs migrate test ci clean-logs
.PHONY: coverage-report

COMPOSE=docker compose
SERVICE=api

help:
	@echo "Make targets:"
	@echo "  build        Rebuild the \"api\" image (no cache)"
	@echo "  up           Rebuild image then start containers (detached)"
	@echo "  down         Stop and remove containers"
	@echo "  re           Rebuild api image and restart the api service"
	@echo "  clear		  Remove test logs, TestResults and coverage artifacts"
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

clear:
	@echo "Removing test logs, TestResults and coverage files (safe)"
	-@rm -rf TestResults
	-@rm -f *.log
	-@rm -f test-results.trx
	-@find . -type f \( -name 'coverage.*.xml' -o -name 'coverage.cobertura.xml' -o -name '*.coverage' -o -name 'integration_test_run.log' \) -print -delete || true
	-@rm -rf coverage-report
	@echo "Done."

test:
	dotnet test Tests/API.Tests.csproj --results-directory TestResults/unit --collect:"XPlat Code Coverage"
	dotnet test IntegrationTests/IntegrationTests.csproj --results-directory TestResults/integration --collect:"XPlat Code Coverage"	
	@echo "Generating HTML coverage report..."
	@if ! command -v reportgenerator >/dev/null 2>&1; then \
	  echo "reportgenerator not found, installing..."; \
	  dotnet tool install -g dotnet-reportgenerator-globaltool || true; \
	  export PATH="$$PATH:$$HOME/.dotnet/tools"; \
	fi
	@UNIT=$$(find TestResults/unit -type f -name '*coverage.cobertura.xml' | head -n1 || true); \
	INT=$$(find TestResults/integration -type f -name '*coverage.cobertura.xml' | head -n1 || true); \
	if [ -n "$$UNIT" ] || [ -n "$$INT" ]; then \
	  REPORTS=""; \
	  [ -n "$$UNIT" ] && REPORTS="$$REPORTS$$UNIT"; \
	  [ -n "$$INT" ] && REPORTS="$$REPORTS;$$INT"; \
	  echo "Using reports: $$REPORTS"; \
	  reportgenerator -reports:"$$REPORTS" -targetdir:coverage-report/combined -reporttypes:Html;HtmlSummary;TextSummary || true; \
	  echo "HTML coverage report is in coverage-report/combined/index.htm"; \
	else \
	  echo "No coverage XML files found under TestResults/"; \
	fi
	
