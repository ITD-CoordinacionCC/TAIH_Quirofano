-- QX-07: lista de verificación de cirugía segura. Cada fase (entrada, pausa quirúrgica y salida)
-- se registra una sola vez por cirugía, con todos sus puntos confirmados; responsable es el
-- client_id de quien la registró. La hora es local del hospital, sin zona.

CREATE TABLE fases_cirugia_segura (
    id            bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave         uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id    bigint       NOT NULL REFERENCES cirugias (id),
    fase          varchar(16)  NOT NULL,
    responsable   varchar(60)  NOT NULL,
    registrada_en timestamp(0) NOT NULL,
    -- QX-07.4: la misma fase no se registra dos veces.
    CONSTRAINT uq_fases_cirugia_segura UNIQUE (cirugia_id, fase),
    CONSTRAINT ck_fases_cirugia_segura_fase CHECK (fase IN ('ENTRADA', 'PAUSA_QUIRURGICA', 'SALIDA')),
    CONSTRAINT ck_fases_cirugia_segura_responsable CHECK (responsable <> '')
);

-- QX-07.5: el último conteo de gasas e instrumental de la cirugía; un recuento lo reemplaza.
CREATE TABLE conteos_quirurgicos (
    id                        bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave                     uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id                bigint       NOT NULL UNIQUE REFERENCES cirugias (id),
    gasas_entregadas          smallint     NOT NULL,
    gasas_contadas            smallint     NOT NULL,
    instrumental_entregado    smallint     NOT NULL,
    instrumental_contado      smallint     NOT NULL,
    instrumental_no_utilizado smallint     NOT NULL,
    responsable               varchar(60)  NOT NULL,
    registrado_en             timestamp(0) NOT NULL,
    CONSTRAINT ck_conteos_cantidades CHECK (
        gasas_entregadas BETWEEN 0 AND 1000 AND gasas_contadas BETWEEN 0 AND 1000
        AND instrumental_entregado BETWEEN 0 AND 1000 AND instrumental_contado BETWEEN 0 AND 1000
        AND instrumental_no_utilizado BETWEEN 0 AND instrumental_entregado),
    CONSTRAINT ck_conteos_responsable CHECK (responsable <> '')
);
