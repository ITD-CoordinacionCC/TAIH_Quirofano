-- QX-14: incidencias y eventos adversos de una cirugía. Se guardan solo si Expediente las recibe
-- (ENV-002), con el folio del documento. autor_uuid es la persona del equipo que la reporta, con
-- su clave pública de Trabajo Social, sin llave foránea.
--
-- cirugias.ultimo_numero_incidencia numera el folioReferencia (QX-...-INC-001). El número se
-- reserva antes de llamar a Expediente y no se reutiliza: Expediente trata como repetido un
-- documento con el mismo folioReferencia y descartaría una incidencia distinta.

ALTER TABLE cirugias ADD COLUMN ultimo_numero_incidencia integer NOT NULL DEFAULT 0;

CREATE TABLE incidencias_cirugia (
    id              bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave           uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id      bigint       NOT NULL REFERENCES cirugias (id),
    numero          integer      NOT NULL,
    tipo            varchar(20)  NOT NULL,
    descripcion     varchar(500) NOT NULL,
    ocurrio_en      timestamp(0) NOT NULL,
    autor_uuid      uuid         NOT NULL,
    folio_documento varchar(60)  NOT NULL,
    responsable     varchar(60)  NOT NULL,
    registrada_en   timestamp(0) NOT NULL,
    CONSTRAINT uq_incidencias_numero UNIQUE (cirugia_id, numero),
    CONSTRAINT ck_incidencias_tipo CHECK (tipo IN (
        'EVENTO_ADVERSO', 'EVENTO_CENTINELA', 'CUASIFALLA', 'FALLA_EQUIPO', 'SUSPENSION', 'OTRA')),
    CONSTRAINT ck_incidencias_textos CHECK (descripcion <> '' AND folio_documento <> '' AND responsable <> '')
);
