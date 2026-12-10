#!/usr/bin/env bash
# Punto de entrada de la réplica. Con el volumen vacío, se clona de la principal con
# pg_basebackup -R (deja standby.signal y primary_conninfo) y arranca en hot standby.
# Variables de entorno: DB_PRINCIPAL_HOST, DB_PRINCIPAL_PUERTO, REPLICACION_USUARIO y
# REPLICACION_PASSWORD.
set -euo pipefail

: "${DB_PRINCIPAL_HOST:?Falta DB_PRINCIPAL_HOST}"
: "${DB_PRINCIPAL_PUERTO:=5432}"
: "${REPLICACION_USUARIO:?Falta REPLICACION_USUARIO}"
: "${REPLICACION_PASSWORD:?Falta REPLICACION_PASSWORD}"

if [ ! -s "$PGDATA/PG_VERSION" ]; then
    until pg_isready -q -h "$DB_PRINCIPAL_HOST" -p "$DB_PRINCIPAL_PUERTO"; do
        echo "Esperando a la base principal..."
        sleep 2
    done

    mkdir -p "$PGDATA"
    chown postgres:postgres "$PGDATA"
    chmod 0700 "$PGDATA"

    export PGPASSWORD="$REPLICACION_PASSWORD"
    gosu postgres pg_basebackup -h "$DB_PRINCIPAL_HOST" -p "$DB_PRINCIPAL_PUERTO" \
        -U "$REPLICACION_USUARIO" -D "$PGDATA" -R -X stream
    unset PGPASSWORD
fi

exec docker-entrypoint.sh postgres
