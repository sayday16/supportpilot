#!/bin/sh
set -eu

while true; do
  file="/backups/${PGDATABASE}-$(date -u +%Y%m%d-%H%M%S).dump"
  pg_dump --format=custom --file="$file.tmp"
  mv "$file.tmp" "$file"
  echo "Backup written: $file"
  find /backups -name "*.dump" -mtime "+${BACKUP_KEEP_DAYS}" -delete
  sleep "${BACKUP_INTERVAL_SECONDS}"
done
