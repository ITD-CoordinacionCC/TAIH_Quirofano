-- REC-003: bitácora de accesos a la API para Seguridad Informática. Una fila por cada petición
-- que recibe la API, aceptada o rechazada (401, 403, 429, logins fallidos). usuario y rol van en
-- NULL cuando la petición no trae un token válido. No guarda el contenido de las peticiones, el
-- query string ni datos de pacientes.

CREATE TABLE bitacora_accesos (
    id               bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave            uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    fecha            timestamp(0) NOT NULL,
    usuario          varchar(60)  NULL,
    rol              varchar(20)  NULL,
    metodo           varchar(10)  NOT NULL,
    ruta             varchar(200) NOT NULL,
    codigo_respuesta integer      NOT NULL,
    ip               varchar(45)  NULL,
    CONSTRAINT ck_bitacora_accesos_codigo CHECK (codigo_respuesta BETWEEN 100 AND 599)
);

CREATE INDEX ix_bitacora_accesos_fecha ON bitacora_accesos (fecha, id);
