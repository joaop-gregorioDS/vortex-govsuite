#!/usr/bin/env bash
set -euo pipefail

BACKUP_DIR="${BACKUP_DIR:-$HOME/backups/vortex-gov}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"
CONTAINER="vortex-gov-prod-postgres"
DB_USER="${POSTGRES_USER:-vortex}"
DB_NAME="${POSTGRES_DB:-vortex_gov}"

mkdir -p "$BACKUP_DIR"
STAMP=$(date +%F_%H-%M-%S)
TARGET="$BACKUP_DIR/vortex-gov-$STAMP.sql.gz"

docker exec "$CONTAINER" pg_dump -U "$DB_USER" "$DB_NAME" | gzip -9 > "$TARGET"
find "$BACKUP_DIR" -name "vortex-gov-*.sql.gz" -mtime +"$RETENTION_DAYS" -delete

echo "[OK] Backup criado: $TARGET ($(du -h "$TARGET" | cut -f1))"
