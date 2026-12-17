#!/usr/bin/env bash
# Backs up an Embarance stack: the database (pg_dump, custom format) and the API's data volumes (documents and the
# token-signing and data-protection keys). The database is dumped first: every document row in the dump has its file
# written before the row was committed, so the archive taken afterwards contains it.
# RabbitMQ is not backed up: messages leave the database through the outbox and jobs live in the database.
#
# Usage (from the repository root, where docker-compose.yml is):
#   scripts/backup.sh                       # into ./backups, keeps 14 days
#   BACKUP_DIR=/srv/backups RETENTION_DAYS=30 scripts/backup.sh
# The compose project is taken from COMPOSE_PROJECT_NAME as usual.
set -euo pipefail

BACKUP_DIR="${BACKUP_DIR:-./backups}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"
HELPER_IMAGE="${HELPER_IMAGE:-alpine:3.22}"

stamp="$(date -u +%Y%m%dT%H%M%SZ)"
target="$BACKUP_DIR/embarance-$stamp"
mkdir -p "$target"
target="$(cd "$target" && pwd)"

api="$(docker compose ps -aq api)"
if [ -z "$api" ]; then
  echo "The api container does not exist; start the stack once before backing it up." >&2
  exit 1
fi

echo "Dumping the database..."
docker compose exec -T postgres sh -c 'pg_dump -U "$POSTGRES_USER" -d "${POSTGRES_DB:-$POSTGRES_USER}" -Fc' > "$target/database.dump"

echo "Archiving documents and keys..."
MSYS_NO_PATHCONV=1 docker run --rm --volumes-from "$api:ro" -v "$target:/backup" "$HELPER_IMAGE" \
  tar czf /backup/files.tar.gz --numeric-owner -C /app/data documents keys

(cd "$target" && sha256sum database.dump files.tar.gz > SHA256SUMS)
echo "Backup written to $target ($(du -sh "$target" | cut -f1))."

# Older backups beyond the retention period are removed; this run's is never among them.
find "$BACKUP_DIR" -mindepth 1 -maxdepth 1 -type d -name 'embarance-*' -mtime +"$RETENTION_DAYS" -print -exec rm -rf {} +
