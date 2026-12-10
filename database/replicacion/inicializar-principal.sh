#!/usr/bin/env bash
# Lo ejecuta la base principal al inicializarse (montado en docker-entrypoint-initdb.d).
# 1. Crea el rol de replicación y su regla en pg_hba.conf con scram-sha-256.
# 2. Ejecuta en orden los scripts numerados del esquema (database/scripts, montado en
#    ESQUEMA_DIR). La réplica recibe el esquema por la replicación.
# Variables de entorno: REPLICACION_USUARIO, REPLICACION_PASSWORD y ESQUEMA_DIR.
set -euo pipefail

: "${REPLICACION_USUARIO:?Falta REPLICACION_USUARIO}"
: "${REPLICACION_PASSWORD:?Falta REPLICACION_PASSWORD}"
: "${ESQUEMA_DIR:=/qx-database/scripts}"

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
    -v usuario="$REPLICACION_USUARIO" -v password="$REPLICACION_PASSWORD" <<'SQL'
SET password_encryption = 'scram-sha-256';
CREATE ROLE :"usuario" WITH REPLICATION LOGIN PASSWORD :'password';
SQL

echo "host replication ${REPLICACION_USUARIO} all scram-sha-256" >> "$PGDATA/pg_hba.conf"

for script in "$ESQUEMA_DIR"/*.sql; do
    echo "Ejecutando $script"
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -f "$script"
done
