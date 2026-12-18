#!/usr/bin/env bash
# Daily backup of the database (pg_dump custom format) and the stored documents into /opt/embarance/backups.
# Keeps 7 daily and 4 weekly (Sunday) copies. They stay on the same disk; copy them off the server as well.
# The database is dumped first: every document row in it had its file written before the row was committed, so the
# archive taken afterwards contains it. RabbitMQ and the model are not backed up (jobs live in the database; the
# model is pulled again on deploy).
# Restore: docker compose -f /opt/embarance/compose.yml exec -T postgres \
#            pg_restore -U embarance -d embarance --clean --if-exists < embarance-<date>.dump
set -euo pipefail

APP_DIR=/opt/embarance
DIR="$APP_DIR/backups"
stamp="$(date +%F)"
compose=(docker compose -f "$APP_DIR/compose.yml" --env-file "$APP_DIR/.env")

umask 077
install -d -m 700 "$DIR/daily" "$DIR/weekly"

# exec forwards stdin to the container; keep it from swallowing the input of a script that called this one.
"${compose[@]}" exec -T postgres pg_dump -U embarance -Fc embarance < /dev/null > "$DIR/daily/embarance-$stamp.dump.tmp"
mv "$DIR/daily/embarance-$stamp.dump.tmp" "$DIR/daily/embarance-$stamp.dump"
tar -C "$APP_DIR/data" -czf "$DIR/daily/documents-$stamp.tar.gz" documents

if [[ "$(date +%u)" == 7 ]]; then
  cp "$DIR/daily/embarance-$stamp.dump" "$DIR/daily/documents-$stamp.tar.gz" "$DIR/weekly/"
fi

find "$DIR/daily" -type f -mtime +7 -delete
find "$DIR/weekly" -type f -mtime +28 -delete
echo "$(date -Is) backup $stamp: $(du -sh "$DIR/daily/embarance-$stamp.dump" | cut -f1) database"
