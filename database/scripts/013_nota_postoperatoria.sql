-- QX-09: nota postoperatoria de la cirugía, una por cirugía (QX-09.3), con sus piezas enviadas a
-- patología. Las cuentas de gasas e instrumental no se guardan aquí: salen del conteo de cirugía
-- segura (QX-07.5), que debe ser correcto para terminar la cirugía (QX-07.6).
-- cirujano_uuid es el cirujano del equipo, con su clave pública de Trabajo Social (ENV-004), sin
-- llave foránea. folio_documento es el que da Expediente a la nota (ENV-002).

CREATE TABLE notas_postoperatorias (
    id                      bigint        GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave                   uuid          NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id              bigint        NOT NULL UNIQUE REFERENCES cirugias (id),
    procedimiento_realizado varchar(150)  NOT NULL,
    hallazgos               varchar(1000) NOT NULL,
    sangrado_ml             integer       NOT NULL,
    complicaciones          varchar(500)  NOT NULL,
    cirujano_uuid           uuid          NOT NULL,
    folio_documento         varchar(40)   NOT NULL,
    responsable             varchar(60)   NOT NULL,
    registrada_en           timestamp(0)  NOT NULL,
    CONSTRAINT ck_notas_postoperatorias_textos CHECK (
        procedimiento_realizado <> '' AND hallazgos <> '' AND complicaciones <> '' AND folio_documento <> ''),
    CONSTRAINT ck_notas_postoperatorias_sangrado CHECK (sangrado_ml BETWEEN 0 AND 20000)
);

CREATE TABLE piezas_patologia (
    id          bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave       uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    nota_id     bigint       NOT NULL REFERENCES notas_postoperatorias (id),
    descripcion varchar(200) NOT NULL,
    CONSTRAINT ck_piezas_patologia_descripcion CHECK (descripcion <> '')
);

CREATE INDEX ix_piezas_patologia_nota ON piezas_patologia (nota_id, id);
