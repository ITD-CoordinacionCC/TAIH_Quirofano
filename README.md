# TAIH_Quirofano
Sistema de gestión y procesos del área de Quirofano

## Alta de cuentas

`POST api/auth/token` solo emite tokens a cuentas registradas en la tabla `cuentas`:
personal del módulo (un rol `QX_*`) y cuentas de servicio de otros módulos (rol `SERVICIO`
con el código del módulo). La base solo guarda el hash bcrypt del secreto.

Para dar de alta una cuenta, o ponerle un secreto nuevo si ya existe, se ejecuta con la
base principal levantada:

```bash
docker compose exec db-principal /qx-database/cuentas/alta-cuenta.sh <client_id> <rol> [modulo]
```

En **Git Bash en Windows** se antepone `MSYS_NO_PATHCONV=1`, porque si no Git Bash convierte
la ruta `/qx-database/...` en una ruta de Windows y `docker compose exec` falla:

```bash
MSYS_NO_PATHCONV=1 docker compose exec db-principal /qx-database/cuentas/alta-cuenta.sh <client_id> <rol> [modulo]
```

| Argumento | Valores |
|---|---|
| `client_id` | Minúsculas, números y guiones; máximo 60 caracteres |
| `rol` | `QX_JEFE`, `QX_CIRUJANO`, `QX_ANESTESIOLOGO`, `QX_ENFERMERIA`, `QX_APOYO`, `QX_LIMPIEZA` o `SERVICIO` |
| `modulo` | Solo con `SERVICIO`: `CE`, `URG`, `PH`, `FAR`, `ALM`, `TS` o `SEG` |

Ejemplos:

```bash
MSYS_NO_PATHCONV=1 docker compose exec db-principal /qx-database/cuentas/alta-cuenta.sh jefe-quirofano QX_JEFE
MSYS_NO_PATHCONV=1 docker compose exec db-principal /qx-database/cuentas/alta-cuenta.sh farmacia SERVICIO FAR
```

Reglas para los secretos:

- El script genera el secreto al azar y lo muestra **una sola vez**; no se pasa como argumento.
- Cada integrante lo ejecuta en su propia terminal. El secreto no se pega en chats, issues,
  commits ni en sesiones de asistentes de código.
- En el servidor, un integrante lo ejecuta por `ssh` en la ruta del despliegue.
- El secreto de una cuenta de servicio se entrega al otro equipo por un enlace de un solo uso.
- Si un secreto se filtra, se vuelve a ejecutar el script con el mismo `client_id`: el secreto
  anterior deja de servir.

## Pruebas

Las pruebas de la API usan un PostgreSQL 18 real. `QX_PRUEBAS_CONEXION` apunta a un servidor
con un usuario que puede crear bases; las pruebas crean ahí `quirofano_pruebas` con los
scripts de `database/scripts` (nunca la base de desarrollo):

```bash
docker run -d --name qx-pruebas -e POSTGRES_USER=qx_pruebas -e POSTGRES_PASSWORD=<password> \
  -p 127.0.0.1:55432:5432 postgres:18
export QX_PRUEBAS_CONEXION="Host=127.0.0.1;Port=55432;Username=qx_pruebas;Password=<password>;Database=postgres"
dotnet test -c Release -p:CollectCoverage=true -p:CoverletOutputFormat=opencover
```
