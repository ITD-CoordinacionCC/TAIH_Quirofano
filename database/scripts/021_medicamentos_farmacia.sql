-- QX-22: pedidos de medicamentos a Farmacia para una cirugía (ENV-010). Se guardan solo si
-- Farmacia los recibe, con el folio del despacho que da. folio_referencia es el que Quirófano
-- manda y no se repite, porque Farmacia lo usa para detectar pedidos repetidos. anestesiologo_uuid
-- es el anestesiólogo del equipo, con su clave pública de Trabajo Social, sin llave foránea.

CREATE SEQUENCE despachos_folio_seq;

CREATE TABLE despachos_farmacia (
    id                 bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave              uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id         bigint       NOT NULL REFERENCES cirugias (id),
    folio_referencia   varchar(30)  NOT NULL UNIQUE,
    folio_despacho     varchar(60)  NOT NULL,
    estado_farmacia    varchar(20)  NOT NULL,
    anestesiologo_uuid uuid         NOT NULL,
    alergias_validadas boolean      NOT NULL,
    responsable        varchar(60)  NOT NULL,
    solicitado_en      timestamp(0) NOT NULL,
    CONSTRAINT ck_despachos_folios CHECK (folio_referencia <> '' AND folio_despacho <> ''),
    CONSTRAINT ck_despachos_estado CHECK (estado_farmacia <> ''),
    CONSTRAINT ck_despachos_responsable CHECK (responsable <> '')
);

CREATE INDEX ix_despachos_cirugia ON despachos_farmacia (cirugia_id, id);

CREATE TABLE despacho_medicamentos (
    id                 bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    despacho_id        bigint      NOT NULL REFERENCES despachos_farmacia (id),
    clave_medicamento  varchar(30) NOT NULL,
    dosis              varchar(50) NOT NULL,
    via_administracion varchar(30) NOT NULL,
    cantidad           integer     NOT NULL,
    CONSTRAINT ck_despacho_medicamentos_datos CHECK (clave_medicamento <> '' AND dosis <> '' AND via_administracion <> ''),
    CONSTRAINT ck_despacho_medicamentos_cantidad CHECK (cantidad BETWEEN 1 AND 9999)
);

CREATE INDEX ix_despacho_medicamentos_despacho ON despacho_medicamentos (despacho_id);
