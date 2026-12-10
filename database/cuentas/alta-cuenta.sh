#!/usr/bin/env bash
# Da de alta una cuenta para POST api/auth/token, o le pone un secreto nuevo si ya existe.
# Se ejecuta dentro del contenedor de la base principal:
#   docker compose exec db-principal /qx-database/cuentas/alta-cuenta.sh <client_id> <rol> [modulo]
# El secreto se genera al azar aquí mismo, se muestra UNA sola vez en la terminal de quien
# lo ejecuta y en la base solo queda su hash bcrypt (costo 12). No se pasa como argumento,
# así que no queda en el historial ni en la lista de procesos.
set -euo pipefail

uso() {
    echo "Uso: alta-cuenta.sh <client_id> <rol> [modulo]" >&2
    echo "  rol: QX_JEFE, QX_CIRUJANO, QX_ANESTESIOLOGO, QX_ENFERMERIA, QX_APOYO, QX_LIMPIEZA o SERVICIO" >&2
    echo "  modulo (solo con SERVICIO): CE, URG, PH, HOS, FAR, ALM, TS o SEG" >&2
    exit 1
}

[ "$#" -ge 2 ] && [ "$#" -le 3 ] || uso
client_id="$1"
rol="$2"
modulo="${3:-}"

aleatorio="$(head -c 48 /dev/urandom | base64 -w0 | tr -d '+/=')"
secreto="${aleatorio:0:40}"
[ "${#secreto}" -eq 40 ] || { echo "No se pudo generar el secreto; vuelve a intentarlo." >&2; exit 1; }

{
    printf '\\set secreto %s\n' "$secreto"
    cat <<'SQL'
INSERT INTO cuentas (client_id, secret_hash, rol, modulo)
VALUES (:'client_id', crypt(:'secreto', gen_salt('bf', 12)), :'rol', NULLIF(:'modulo', ''))
ON CONFLICT (client_id) DO UPDATE
    SET secret_hash = EXCLUDED.secret_hash,
        rol = EXCLUDED.rol,
        modulo = EXCLUDED.modulo,
        activa = true;
SQL
} | psql -v ON_ERROR_STOP=1 -q --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
    -v client_id="$client_id" -v rol="$rol" -v modulo="$modulo"

echo "Cuenta lista. Guarda el secreto ahora: no se vuelve a mostrar."
echo "client_id:     $client_id"
echo "client_secret: $secreto"
