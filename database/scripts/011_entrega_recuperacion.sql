-- QX-13.1: entrega del paciente a Piso para su recuperación (ENV-015), una por cirugía terminada.
-- folio_ingreso es el folio que da Piso. entregado_por_uuid es la circulante del equipo, con su
-- clave pública de Trabajo Social (ENV-004), sin llave foránea. responsable es la cuenta que la
-- registró. La hora es local del hospital, sin zona.

CREATE TABLE entregas_recuperacion (
    id                  bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave               uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id          bigint       NOT NULL UNIQUE REFERENCES cirugias (id),
    folio_ingreso       varchar(30)  NOT NULL,
    tipo_anestesia      varchar(10)  NOT NULL,
    indicaciones        varchar(500) NOT NULL,
    entregado_por_uuid  uuid         NOT NULL,
    hora_salida_sala    timestamp(0) NOT NULL,
    responsable         varchar(60)  NOT NULL,
    CONSTRAINT ck_entregas_recuperacion_folio_ingreso CHECK (folio_ingreso <> ''),
    CONSTRAINT ck_entregas_recuperacion_tipo_anestesia CHECK (tipo_anestesia IN ('GENERAL', 'REGIONAL', 'LOCAL', 'SEDACION')),
    CONSTRAINT ck_entregas_recuperacion_indicaciones CHECK (indicaciones <> '')
);
