# Simuladores de los módulos externos

Mientras un módulo consumido no está `Disponible`, su URL apunta a un WireMock con los mappings
de `simuladores/<modulo>/mappings/`. Responden según el **contrato acordado** de
`peticiones-modulos-enviadas.md` (ENV-001 a ENV-017). Cuando el módulo real esté `Disponible`,
se pone su URL en `.env` y se borra su carpeta y su servicio de `docker-compose.yml`.

Se levantan con el perfil `simuladores` de Compose (`COMPOSE_PROFILES=simuladores` en `.env`).
Las pruebas automáticas nunca los usan: allí cada cliente tiene un handler falso (sección 15).

## Reglas comunes

- Toda petición sin `Authorization: Bearer ...` responde **401**. El simulador no valida el token.
- Los errores usan el formato de CONTRATO-HOSPITAL v0.2: `{ "errors": [ { "code", "title", "detail", "status" } ] }`, con `code` en MAYÚSCULAS, `title` con el texto estándar del código HTTP y `detail` en español. Trabajo Social, Almacén y Farmacia acordaron el formato anterior y sus simuladores responden `{ "errors": [ "texto" ] }`.
- Los folios se arman con la clave de origen (`claveOrigen`, `uidSolicitudOrigen` o
  `folioReferencia`), así que un reintento con la misma clave recibe el mismo folio.
- Una petición que no cumple el contrato (falta un campo o un valor no es válido) responde
  **400**.

## Valores especiales para provocar errores

| Módulo | Petición | Valor | Respuesta |
|---|---|---|---|
| Expediente | ENV-001 resumen clínico | `pacienteUuid` `00000000-0000-0000-0000-000000000404` | 404 |
| Expediente | ENV-001 resumen clínico | `pacienteUuid` `00000000-0000-0000-0000-000000000503` | 503 |
| Expediente | ENV-002 documento | `tipoDocumento` distinto de `NOTA_ANESTESICA`, `NOTA_POSTOPERATORIA` o `INCIDENCIA_QUIRURGICA` | 400 |
| Trabajo Social | ENV-003 identidad | `pacienteUuid` `...000000000404` / `...000000000503` | 404 / 503 |
| Trabajo Social | ENV-004 personal | `personalUuid` `...000000000404` / `...000000000503` | 404 / 503 |
| Trabajo Social | ENV-004 personal | `personalUuid` `00000000-0000-0000-0000-000000000100` | 200 con `activo: false` |
| Banco de Sangre | ENV-005 disponibilidad | `grupo=AB&rh=NEGATIVO` | 200 con `disponibles: 0` |
| Banco de Sangre | ENV-005 disponibilidad | `grupo=B&rh=NEGATIVO` | 503 |
| Banco de Sangre | ENV-005 disponibilidad | sin `componente` o fuera del catálogo | 400 |
| Banco de Sangre | ENV-007 cancelación | folio `SOL-ENTREGADA` | 409 |
| Almacén | ENV-011 y ENV-012 | un artículo con `claveArticulo` `ALM-NO-EXISTE` | 404 |
| Almacén | ENV-013 artículo | una clave que no está en `equipo.md` (Datos iniciales) | 404 |
| Piso | ENV-014 reserva de cama | `pacienteUuid` `00000000-0000-0000-0000-000000000409` | 409 (ya hospitalizado) |
| Piso | ENV-015 entrega | `folioReserva` `PH-RC-NO-EXISTE` / `PH-RC-RECHAZADA` | 404 / 409 |
| Imagenología | ENV-016 solicitud | `estudio` distinto de `FLUOROSCOPIA` o `RADIOGRAFIA_PORTATIL` | 400 |
| Imagenología | ENV-017 consulta | folio `IMG-NO-EXISTE` | 404 |

Para simular que un módulo no responde, basta con detener su contenedor
(`docker compose stop sim-<modulo>`).
