#!/usr/bin/env bash
set -euo pipefail

# Wait for TCP port availability (works in bash with /dev/tcp)
: "${DB_HOST:=db}"
: "${DB_PORT:=5432}"
: "${RETRIES:=60}"
: "${SLEEP:=2}"

export Stripe__SecretKey="sk_test_51NE7lEL2Px3rKgrlhxonCPZ1wMMyZk5j3Ch7qJRopjWsBHuy6HQU9NCnxwWiwJ44BiaR3Mh1BDAxss2EeatNWnoW00lHsMlR71"


echo "Waiting for database at ${DB_HOST}:${DB_PORT}..."

i=0
while ! bash -c "cat < /dev/tcp/${DB_HOST}/${DB_PORT}" >/dev/null 2>&1; do
  i=$((i+1))
  if [ "$i" -ge "$RETRIES" ]; then
    echo "Timed out waiting for database at ${DB_HOST}:${DB_PORT}" >&2
    exit 1
  fi
  echo "Waiting for DB... (${i}/${RETRIES})"
  sleep "$SLEEP"
done

echo "Database reachable, starting application."

echo "Restoring dotnet tools (if any)..."
if [ -f "/src/.config/dotnet-tools.json" ]; then
  (cd /src && dotnet tool restore) || true
fi

echo "Running migrations via 'dotnet ef database update'..."
(
  cd /src/API || exit 1
  if dotnet ef database update; then
    echo "dotnet ef database update succeeded"
  else
    echo "dotnet ef database update failed; will rely on app-based migrations" >&2
  fi
)

exec dotnet /app/publish/API.dll
