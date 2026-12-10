-- QX-12: estudios de imagen que el cirujano pide a Imagenología durante la cirugía (ENV-016). Su
-- clave es la claveOrigen del pedido; el folio de Imagenología sirve para confirmar después que
-- la recibió y sabe qué se le pidió (ENV-017).

CREATE TABLE estudios_imagen (
    id                 bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave              uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id         bigint       NOT NULL REFERENCES cirugias (id),
    estudio            varchar(25)  NOT NULL,
    indicaciones       varchar(250) NOT NULL,
    cirujano_uuid      uuid         NOT NULL,
    folio_imagenologia varchar(40)  NOT NULL UNIQUE,
    responsable        varchar(60)  NOT NULL,
    solicitado_en      timestamp(0) NOT NULL,
    CONSTRAINT ck_estudios_imagen_estudio CHECK (estudio IN ('FLUOROSCOPIA', 'RADIOGRAFIA_PORTATIL')),
    CONSTRAINT ck_estudios_imagen_textos CHECK (indicaciones <> '' AND folio_imagenologia <> '' AND responsable <> '')
);

CREATE INDEX ix_estudios_imagen_cirugia ON estudios_imagen (cirugia_id, id);
