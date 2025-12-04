.PHONY: help build up down re logs migrate test ci clean-logs
.PHONY: coverage-report coverage-unit coverage-integration release

COMPOSE=docker compose
SERVICE=api
FRONT_SERVICE=frontoffice
BACKOFFICE_SERVICE=backoffice


help:
	@echo "Make targets:"
	@echo "  build        Rebuild the \"api\" image (no cache)"
	@echo "  up           Rebuild image then start containers (detached)"
	@echo "  down         Stop and remove containers"
	@echo "  re           Rebuild api image and restart the api service"
	@echo "  clear		  Remove test logs, TestResults and coverage artifacts"
	@echo "  logs         Follow logs for the api service"
	@echo "  migrate      Run dotnet ef database update inside the api container"
	@echo "  test      	  Run tests and generate combined coverage report"
	@echo "  coverage-unit          Generate coverage report for unit tests only"
	@echo "  coverage-integration   Generate coverage report for integration tests only"
	@echo "  release      Build and extract FrontOffice APK for release"

build:
	@echo "Rebuilding image for '$(SERVICE)' (no cache)..."
		$(COMPOSE) build --no-cache $(SERVICE) $(FRONT_SERVICE) $(BACKOFFICE_SERVICE)

up: build
	@echo "Starting services (detached)..."
	$(COMPOSE) up -d --remove-orphans $(SERVICE) $(FRONT_SERVICE) $(BACKOFFICE_SERVICE)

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
	  reportgenerator "-reports:$$REPORTS" "-targetdir:coverage-report/combined" "-reporttypes:Html;HtmlSummary;TextSummary" || true; \
	  echo ""; \
	  echo "HTML coverage report is in coverage-report/combined/index.html"; \
	  echo "Text summary is in coverage-report/combined/Summary.txt"; \
	  echo ""; \
	  if [ -f coverage-report/combined/Summary.txt ]; then \
	    cat coverage-report/combined/Summary.txt; \
	  fi; \
	else \
	  echo "No coverage XML files found under TestResults/"; \
	fi
	
coverage-unit:
	@echo "Generating coverage report for unit tests only..."
	@UNIT=$$(find TestResults/unit -type f -name '*coverage.cobertura.xml' | head -n1 || true); \
	if [ -n "$$UNIT" ]; then \
	  reportgenerator "-reports:$$UNIT" "-targetdir:coverage-report/unit" "-reporttypes:Html;HtmlSummary;TextSummary" || true; \
	  echo ""; \
	  echo "Unit test coverage report is in coverage-report/unit/index.html"; \
	  echo ""; \
	  if [ -f coverage-report/unit/Summary.txt ]; then \
	    cat coverage-report/unit/Summary.txt; \
	  fi; \
	else \
	  echo "No unit test coverage files found. Run 'make test' first."; \
	fi

coverage-integration:
	@echo "Generating coverage report for integration tests only..."
	@INT=$$(find TestResults/integration -type f -name '*coverage.cobertura.xml' | head -n1 || true); \
	if [ -n "$$INT" ]; then \
	  reportgenerator "-reports:$$INT" "-targetdir:coverage-report/integration" "-reporttypes:Html;HtmlSummary;TextSummary" || true; \
	  echo ""; \
	  echo "Integration test coverage report is in coverage-report/integration/index.html"; \
	  echo ""; \
	  if [ -f coverage-report/integration/Summary.txt ]; then \
	    cat coverage-report/integration/Summary.txt; \
	  fi; \
	else \
	  echo "No integration test coverage files found. Run 'make test' first."; \
	fi

release:
	@echo "Building FrontOffice APK for release..."
	@echo "Removing old Android structure..."
	@rm -rf FrontOffice/android
	@echo "Creating fresh Android structure..."
	@docker run --rm -v "$(PWD)/FrontOffice:/app" -w /app ghcr.io/cirruslabs/flutter:stable sh -c "\
		flutter create --platforms android . && \
		flutter pub get && \
		flutter build apk --release"
	@if [ -f "FrontOffice/build/app/outputs/flutter-apk/app-release.apk" ]; then \
		cp FrontOffice/build/app/outputs/flutter-apk/app-release.apk ./frontoffice-app-release.apk; \
		echo ""; \
		echo "✓ APK generated successfully: ./frontoffice-app-release.apk"; \
		echo ""; \
	else \
		echo "Error: APK not found after build."; \
		exit 1; \
	fi
