-- QX-08: registro anestésico de la cirugía, uno por cirugía (QX-08.3), con sus medicamentos y
-- eventos. anestesiologo_uuid es el anestesiólogo del equipo, con su clave pública de Trabajo
-- Social (ENV-004), sin llave foránea. folio_documento es el que da Expediente a la nota
-- anestésica (ENV-002). Las horas son locales del hospital, sin zona.

CREATE TABLE anestesias (
    id                 bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave              uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id         bigint       NOT NULL UNIQUE REFERENCES cirugias (id),
    tipo_anestesia     varchar(10)  NOT NULL,
    clasificacion_asa  smallint     NOT NULL,
    hora_inicio        timestamp(0) NOT NULL,
    hora_fin           timestamp(0) NULL,
    anestesiologo_uuid uuid         NOT NULL,
    folio_documento    varchar(40)  NOT NULL,
    responsable        varchar(60)  NOT NULL,
    registrada_en      timestamp(0) NOT NULL,
    CONSTRAINT ck_anestesias_tipo_anestesia CHECK (tipo_anestesia IN ('GENERAL', 'REGIONAL', 'LOCAL', 'SEDACION')),
    CONSTRAINT ck_anestesias_clasificacion_asa CHECK (clasificacion_asa BETWEEN 1 AND 6),
    CONSTRAINT ck_anestesias_horario CHECK (hora_fin IS NULL OR hora_fin >= hora_inicio),
    CONSTRAINT ck_anestesias_folio_documento CHECK (folio_documento <> '')
);

CREATE TABLE medicamentos_anestesia (
    id           bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave        uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    anestesia_id bigint       NOT NULL REFERENCES anestesias (id),
    nombre       varchar(100) NOT NULL,
    dosis        varchar(50)  NOT NULL,
    via          varchar(30)  NOT NULL,
    CONSTRAINT ck_medicamentos_anestesia_datos CHECK (nombre <> '' AND dosis <> '' AND via <> '')
);

CREATE INDEX ix_medicamentos_anestesia_anestesia ON medicamentos_anestesia (anestesia_id, id);

CREATE TABLE eventos_anestesia (
    id           bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave        uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    anestesia_id bigint       NOT NULL REFERENCES anestesias (id),
    hora         timestamp(0) NOT NULL,
    descripcion  varchar(500) NOT NULL,
    CONSTRAINT ck_eventos_anestesia_descripcion CHECK (descripcion <> '')
);

CREATE INDEX ix_eventos_anestesia_anestesia ON eventos_anestesia (anestesia_id, hora, id);
