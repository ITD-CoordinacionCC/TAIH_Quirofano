#!/usr/bin/env bash
# Lo ejecuta la base principal al inicializarse (montado en docker-entrypoint-initdb.d).
# 1. Crea el rol de replicación y su regla en pg_hba.conf con scram-sha-256.
# 2. Crea el rol de la api, que solo puede leer y escribir datos (no es superusuario).
# 3. Ejecuta en orden los scripts numerados del esquema (database/scripts, montado en
#    ESQUEMA_DIR). La réplica recibe el esquema y los roles por la replicación.
# 4. Deja al rol de la api solo lectura sobre cuentas: las altas se hacen con
#    database/cuentas/alta-cuenta.sh.
# Variables de entorno: REPLICACION_USUARIO, REPLICACION_PASSWORD, API_DB_USUARIO,
# API_DB_PASSWORD y ESQUEMA_DIR.
set -euo pipefail

: "${REPLICACION_USUARIO:?Falta REPLICACION_USUARIO}"
: "${REPLICACION_PASSWORD:?Falta REPLICACION_PASSWORD}"
: "${API_DB_USUARIO:?Falta API_DB_USUARIO}"
: "${API_DB_PASSWORD:?Falta API_DB_PASSWORD}"
: "${ESQUEMA_DIR:=/qx-database/scripts}"

ejecutar_psql() {
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" "$@"
}

ejecutar_psql -v usuario="$REPLICACION_USUARIO" -v password="$REPLICACION_PASSWORD" <<'SQL'
SET password_encryption = 'scram-sha-256';
CREATE ROLE :"usuario" WITH REPLICATION LOGIN PASSWORD :'password';
SQL

echo "host replication ${REPLICACION_USUARIO} all scram-sha-256" >> "$PGDATA/pg_hba.conf"

ejecutar_psql -v usuario="$API_DB_USUARIO" -v password="$API_DB_PASSWORD" <<'SQL'
SET password_encryption = 'scram-sha-256';
CREATE ROLE :"usuario" WITH LOGIN PASSWORD :'password';
GRANT USAGE ON SCHEMA public TO :"usuario";
ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO :"usuario";
ALTER DEFAULT PRIVILEGES IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO :"usuario";
SQL

for script in "$ESQUEMA_DIR"/*.sql; do
    echo "Ejecutando $script"
    ejecutar_psql -f "$script"
done

ejecutar_psql -v usuario="$API_DB_USUARIO" <<'SQL'
REVOKE INSERT, UPDATE, DELETE, TRUNCATE ON cuentas FROM :"usuario";
SQL
