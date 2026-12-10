-- QX-02: solicitudes de cirugía que mandan Consulta Externa, Urgencias y Piso (REC-001,
-- REC-005 y REC-008). paciente_uuid, medico_solicitante_uuid y clave_origen son claves públicas
-- de otros módulos, sin llave foránea. Las fechas van en hora local del hospital, sin zona, como
-- se intercambian con estos módulos (equipo.md, "Fechas").

CREATE SEQUENCE solicitudes_folio_seq;

CREATE TABLE solicitudes_cirugia (
    id                      bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave                   uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    folio                   varchar(20)  NOT NULL UNIQUE,
    modulo_origen           varchar(3)   NOT NULL,
    folio_referencia        varchar(30)  NOT NULL,
    clave_origen            uuid         NULL,
    paciente_uuid           uuid         NOT NULL,
    medico_solicitante_uuid uuid         NULL,
    procedimiento_id        bigint       NOT NULL REFERENCES procedimientos (id),
    diagnostico             varchar(500) NOT NULL,
    cie10                   varchar(10)  NOT NULL,
    tipo_cirugia            varchar(10)  NOT NULL,
    edad_paciente           smallint     NULL,
    paciente_embarazada     boolean      NULL,
    requiere_sangre         boolean      NOT NULL,
    componente_sangre       varchar(25)  NULL,
    unidades_sangre         smallint     NULL,
    estado                  varchar(10)  NOT NULL DEFAULT 'SOLICITADA',
    motivo_rechazo          varchar(500) NULL,
    fecha_solicitud         timestamp(0) NOT NULL,
    -- REC-005: un reenvío con el mismo moduloOrigen y claveOrigen no crea otra solicitud.
    CONSTRAINT uq_solicitudes_origen UNIQUE (modulo_origen, clave_origen),
    CONSTRAINT ck_solicitudes_modulo_origen CHECK (modulo_origen IN ('CE', 'URG', 'PH', 'HOS')),
    CONSTRAINT ck_solicitudes_folio_referencia CHECK (folio_referencia <> ''),
    CONSTRAINT ck_solicitudes_diagnostico CHECK (diagnostico <> ''),
    CONSTRAINT ck_solicitudes_cie10 CHECK (cie10 <> ''),
    CONSTRAINT ck_solicitudes_tipo_cirugia CHECK (tipo_cirugia IN ('ELECTIVA', 'URGENTE', 'EMERGENCIA')),
    CONSTRAINT ck_solicitudes_edad_paciente CHECK (edad_paciente BETWEEN 0 AND 130),
    CONSTRAINT ck_solicitudes_componente_sangre CHECK (componente_sangre IN (
        'ERITROCITOS', 'PLASMA_FRESCO_CONGELADO', 'PLAQUETAS', 'CRIOPRECIPITADO')),
    CONSTRAINT ck_solicitudes_unidades_sangre CHECK (unidades_sangre BETWEEN 1 AND 20),
    -- QX-02.4: con sangre van componente y unidades; sin sangre, los dos en null.
    CONSTRAINT ck_solicitudes_sangre CHECK (
        (requiere_sangre AND componente_sangre IS NOT NULL AND unidades_sangre IS NOT NULL)
        OR (NOT requiere_sangre AND componente_sangre IS NULL AND unidades_sangre IS NULL)),
    CONSTRAINT ck_solicitudes_estado CHECK (estado IN ('SOLICITADA', 'PROGRAMADA', 'RECHAZADA', 'CANCELADA')),
    CONSTRAINT ck_solicitudes_motivo_rechazo CHECK ((estado = 'RECHAZADA') = (motivo_rechazo IS NOT NULL))
);

-- QX-02.2: buscar las otras solicitudes activas del mismo paciente.
CREATE INDEX ix_solicitudes_paciente ON solicitudes_cirugia (paciente_uuid, estado);

-- REC-005: sangre que el módulo de origen pidió a Banco de Sangre (informativa).
CREATE TABLE solicitudes_sangre_estabilizacion (
    id                 bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave              uuid        NOT NULL UNIQUE DEFAULT uuidv7(),
    solicitud_id       bigint      NOT NULL REFERENCES solicitudes_cirugia (id),
    folio_banco_sangre varchar(40) NOT NULL,
    componente         varchar(25) NOT NULL,
    solicitadas        smallint    NOT NULL,
    entregadas         smallint    NOT NULL,
    pendientes         smallint    NOT NULL,
    CONSTRAINT ck_sangre_estabilizacion_folio CHECK (folio_banco_sangre <> ''),
    CONSTRAINT ck_sangre_estabilizacion_componente CHECK (componente IN (
        'ERITROCITOS', 'PLASMA_FRESCO_CONGELADO', 'PLAQUETAS', 'CRIOPRECIPITADO')),
    CONSTRAINT ck_sangre_estabilizacion_cantidades CHECK (
        solicitadas BETWEEN 1 AND 20 AND entregadas >= 0 AND pendientes >= 0)
);

CREATE INDEX ix_sangre_estabilizacion_solicitud ON solicitudes_sangre_estabilizacion (solicitud_id);
