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

## Llave común (provisional)

Solo para la integración, hasta que Seguridad Informática publique sus tokens RS256. Con
`QX_LLAVE_COMUN` en `.env`:

- La API externa también acepta los tokens HS256 con emisor `hospital-seguridad` y audiencia
  `hospital-api` firmados con esa llave, con rol `SERVICIO` y un módulo de la primera lista.
- Quirófano firma con esa llave, con el mismo emisor y audiencia, su token de servicio
  (`sub: quirofano`, `modulo: QX`, `rol: SERVICIO`) para los módulos de la segunda lista. Los demás
  lo siguen recibiendo con emisor `hospital-quirofano`, firmado con `QX_LLAVE_SERVICIO`.

Con `QX_LLAVE_COMUN` vacía, las dos cosas quedan apagadas.

| Variable en `.env` | Valores, separados por comas | Por defecto |
|---|---|---|
| `QX_MODULOS_LLAVE_COMUN` | Códigos de módulo que llaman a Quirófano, como `CE` o `URG` | `CE` |
| `QX_MODULOS_DESTINO_LLAVE_COMUN` | Módulos que Quirófano llama: `Expediente`, `TrabajoSocial`, `BancoSangre`, `Farmacia`, `Almacen`, `Piso`, `Imagenologia` | `Farmacia` |

Después de cambiar `.env`, se aplica con `docker compose up -d api`.

## Programa del día sin token (provisional)

Solo para la integración, hasta que Seguridad Informática emita sus tokens. Con
`QX_PROGRAMA_SIN_TOKEN=true` en `.env`, `GET /api/externa/v1/cirugias` también responde sin token:

- Cualquiera que llegue a la API puede ver el programa de una fecha, con la clave de cada paciente
  y su procedimiento. Se enciende solo mientras haga falta.
- Con token sigue igual: solo Farmacia, Almacén y Trabajo Social, y un token inválido recibe 401.
- Las peticiones sin token quedan en la bitácora de accesos sin usuario ni rol, y sus errores van en
  el formato anterior, `{ "errors": [ "texto" ] }`.
- Ningún otro endpoint cambia.

Por defecto es `false`. Después de cambiar `.env`, se aplica con `docker compose up -d api`.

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

## CI y despliegue

- **CI** (`.github/workflows/actions.yml`): corre en cada pull request y push a `develop` y `main`.
  Restaura (falla con paquetes vulnerables), compila, ejecuta los scripts de `database/scripts`
  en un PostgreSQL 18 desechable, corre las pruebas con cobertura (falla con menos de 80 % de
  branches) y sube el reporte como artifact `cobertura` (1 día).
- **CD** (`.github/workflows/actionsvariables.yml`): corre en cada push a `main` o a mano
  (*Run workflow*). Publica Api y Web, arma el paquete (publicación, `docker-compose.yml`,
  Dockerfiles, `.dockerignore`, `database/` y `simuladores/`), lo copia al servidor por `scp`,
  genera ahí el `.env` y ejecuta `docker compose up -d --build --wait` por `ssh`.

Configuración en *Settings → Secrets and variables → Actions*:

| Tipo | Nombres |
|---|---|
| Variables | `DEPLOY_HOST`, `DEPLOY_PORT`, `DEPLOY_USER`, `DEPLOY_PATH`, `COMPOSE_PROFILES`, `QX_API_PUERTO`, `QX_WEB_PUERTO`, `QX_WEB_COOKIE_SOLO_HTTPS`, `QX_DB_PRINCIPAL_PUERTO`, `QX_DB_REPLICA_PUERTO`, `QX_DB_NOMBRE`, `QX_MODULOS_LLAVE_COMUN`, `QX_MODULOS_DESTINO_LLAVE_COMUN`, `QX_PROGRAMA_SIN_TOKEN` y las `QX_URL_*` |
| Secrets | `DEPLOY_SSH_KEY`, `DEPLOY_KNOWN_HOSTS`, `QX_DB_USUARIO`, `QX_DB_PASSWORD`, `REPLICACION_USUARIO`, `REPLICACION_PASSWORD`, `QX_DB_API_USUARIO`, `QX_DB_API_PASSWORD`, `QX_JWT_LLAVE`, `QX_LLAVE_SERVICIO` y `QX_LLAVE_COMUN` (opcional; ver "Llave común") |

- Una variable vacía toma el valor por defecto de `docker-compose.yml`.
- Los valores no pueden tener comillas simples ni saltos de línea; el CD se detiene sin imprimirlos.
- `DEPLOY_KNOWN_HOSTS` es la salida de `ssh-keyscan -p <puerto> <host>`, revisada a mano.
- Las cuentas (`alta-cuenta.sh`) no se crean en el CD: un integrante las da de alta por `ssh`.
