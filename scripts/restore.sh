#!/usr/bin/env bash
# Restores a backup made by scripts/backup.sh into the running stack: REPLACES its database, documents and keys.
# The API is stopped while restoring and started again afterwards; the other services keep running.
#
# Usage (from the repository root):
#   scripts/restore.sh backups/embarance-20261217T120000Z          # asks for confirmation
#   scripts/restore.sh backups/embarance-20261217T120000Z --yes    # for drills and automation
set -euo pipefail

source_dir="${1:?Give the backup directory to restore}"
HELPER_IMAGE="${HELPER_IMAGE:-alpine:3.22}"
source_dir="$(cd "$source_dir" && pwd)"

(cd "$source_dir" && sha256sum -c --quiet SHA256SUMS) || { echo "The backup's checksums do not match; nothing was changed." >&2; exit 1; }

if [ "${2:-}" != "--yes" ]; then
  read -r -p "This replaces the database, documents and keys of compose project '${COMPOSE_PROJECT_NAME:-embarance}'. Type 'restore' to go on: " answer
  [ "$answer" = "restore" ] || { echo "Cancelled."; exit 1; }
fi

api="$(docker compose ps -aq api)"
if [ -z "$api" ]; then
  echo "The api container does not exist; start the stack once (it creates the volumes) before restoring." >&2
  exit 1
fi

echo "Stopping the API..."
docker compose stop api

echo "Restoring the database..."
docker compose exec -T postgres sh -c 'pg_restore -U "$POSTGRES_USER" -d "${POSTGRES_DB:-$POSTGRES_USER}" --clean --if-exists --no-owner --exit-on-error' \
  < "$source_dir/database.dump"

echo "Restoring documents and keys..."
MSYS_NO_PATHCONV=1 docker run --rm --volumes-from "$api" -v "$source_dir:/backup:ro" "$HELPER_IMAGE" sh -c \
  'find /app/data/documents /app/data/keys -mindepth 1 -delete && tar xzf /backup/files.tar.gz --numeric-owner -C /app/data'

echo "Starting the API..."
docker compose start api
for _ in $(seq 1 60); do
  status="$(docker inspect -f '{{.State.Health.Status}}' "$api" 2>/dev/null || true)"
  if [ "$status" = "healthy" ]; then
    echo "Restored from $source_dir; the API is healthy."
    exit 0
  fi
  sleep 5
done
echo "The API did not become healthy within 5 minutes; check: docker compose logs api" >&2
exit 1
