# TAIH_Quirofano
Sistema de gestión y procesos del área de Quirofano

## Seguridad Informática

Seguridad Informática es el único emisor de tokens del hospital (estándar v1.3: RS256, emisor
`hospital-seguridad`, audiencia `hospital-api`). Quirófano no tiene cuentas ni contraseñas
propias:

- **Web:** el inicio de sesión es el SSO de Seguridad (OpenID Connect, Authorization Code con
  PKCE). "Cerrar sesión" cierra también la sesión de Seguridad.
- **API:** solo acepta tokens de Seguridad, con las llaves públicas que descarga de ella.
- **Llamadas a otros módulos:** Quirófano le pide a Seguridad su token de servicio
  (`client_credentials`), lo guarda y lo renueva antes de que venza.
- Los usuarios y sus roles `QX_*` se administran en Seguridad. Una persona necesita el claim
  `personalUuid`: es lo que queda como responsable de cada registro.

En Seguridad se registra la aplicación `qx-web` (ENV-018), de tipo confidencial, con estas URIs
según la dirección donde se sirva la Web:

| URI | Ruta |
|---|---|
| Retorno del inicio de sesión | `<web>/signin-oidc` |
| Retorno al cerrar sesión | `<web>/signout-callback-oidc` |

| Variable en `.env` | Contenido |
|---|---|
| `QX_SEGURIDAD_URL` | Dirección de Seguridad. La usan el navegador y los contenedores, así que debe resolver en los dos |
| `QX_SEGURIDAD_CLIENT_ID` | Por defecto `qx-web` |
| `QX_SEGURIDAD_CLIENT_SECRET` | Secreto de la aplicación. No se pega en chats, issues, commits ni en sesiones de asistentes de código |
| `QX_SEGURIDAD_REQUIERE_HTTPS` | Por defecto `true`; `false` solo en la red de pruebas, por HTTP |

Fuera de Docker, con `ASPNETCORE_ENVIRONMENT=Development`, Seguridad se espera en
`http://localhost:5089`, y el secreto se da con la variable de entorno
`Seguridad__ClientSecret`.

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
| Variables | `DEPLOY_HOST`, `DEPLOY_PORT`, `DEPLOY_USER`, `DEPLOY_PATH`, `COMPOSE_PROFILES`, `QX_API_PUERTO`, `QX_WEB_PUERTO`, `QX_WEB_COOKIE_SOLO_HTTPS`, `QX_DB_PRINCIPAL_PUERTO`, `QX_DB_REPLICA_PUERTO`, `QX_DB_NOMBRE`, `QX_SEGURIDAD_URL`, `QX_SEGURIDAD_CLIENT_ID`, `QX_SEGURIDAD_REQUIERE_HTTPS` y las `QX_URL_*` |
| Secrets | `DEPLOY_SSH_KEY`, `DEPLOY_KNOWN_HOSTS`, `QX_DB_USUARIO`, `QX_DB_PASSWORD`, `REPLICACION_USUARIO`, `REPLICACION_PASSWORD`, `QX_DB_API_USUARIO`, `QX_DB_API_PASSWORD` y `QX_SEGURIDAD_CLIENT_SECRET` |

- Una variable vacía toma el valor por defecto de `docker-compose.yml`.
- Los valores no pueden tener comillas simples ni saltos de línea; el CD se detiene sin imprimirlos.
- `DEPLOY_KNOWN_HOSTS` es la salida de `ssh-keyscan -p <puerto> <host>`, revisada a mano.
- Las pruebas no llaman a Seguridad: firman sus tokens con una llave RSA que solo existe mientras corren.
