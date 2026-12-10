-- QX-06: verificación preoperatoria. El jefe asigna como encargado a una cuenta de enfermería o de
-- anestesiología (encargado_verificacion guarda su client_id). Cada verificación registrada guarda
-- su resultado, cómo respondió cada módulo consultado y los puntos que contestó el encargado.

ALTER TABLE cirugias ADD COLUMN encargado_verificacion varchar(60) NULL;

CREATE TABLE verificaciones_preoperatorias (
    id                bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave             uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id        bigint       NOT NULL REFERENCES cirugias (id),
    resultado         varchar(15)  NOT NULL,
    motivo            varchar(500) NULL,
    identidad         varchar(15)  NOT NULL,
    resumen_clinico   varchar(15)  NOT NULL,
    sangre            varchar(15)  NOT NULL,
    sangre_disponible integer      NULL,
    responsable       varchar(60)  NOT NULL,
    registrada_en     timestamp(0) NOT NULL,
    CONSTRAINT ck_verificaciones_resultado CHECK (resultado IN ('APTA', 'NO_APTA', 'NO_VERIFICADO')),
    -- Solo una verificación apta va sin motivo.
    CONSTRAINT ck_verificaciones_motivo CHECK ((resultado = 'APTA') = (motivo IS NULL)),
    CONSTRAINT ck_verificaciones_identidad CHECK (identidad IN ('CONFIRMADO', 'NO_ENCONTRADO', 'NO_VERIFICADO')),
    CONSTRAINT ck_verificaciones_resumen CHECK (resumen_clinico IN ('CONFIRMADO', 'NO_ENCONTRADO', 'NO_VERIFICADO')),
    CONSTRAINT ck_verificaciones_sangre CHECK (sangre IN ('CONFIRMADO', 'NO_VERIFICADO', 'NO_REQUERIDO')),
    CONSTRAINT ck_verificaciones_disponible CHECK (sangre_disponible >= 0)
);

CREATE INDEX ix_verificaciones_cirugia ON verificaciones_preoperatorias (cirugia_id, id);

CREATE TABLE puntos_verificacion (
    id              bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    verificacion_id bigint      NOT NULL REFERENCES verificaciones_preoperatorias (id),
    punto           varchar(40) NOT NULL,
    cumplido        boolean     NOT NULL,
    CONSTRAINT uq_puntos_verificacion UNIQUE (verificacion_id, punto)
);

-- Lo que el módulo de origen ve como ultimoMovimiento en la consulta de su solicitud (REC-001).
-- QX-06.6 registra la suspensión; QX-04 y QX-21 agregan la reprogramación y el retraso.
CREATE TABLE movimientos_cirugia (
    id         bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave      uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id bigint       NOT NULL REFERENCES cirugias (id),
    tipo       varchar(15)  NOT NULL,
    motivo     varchar(500) NOT NULL,
    fecha      timestamp(0) NOT NULL,
    CONSTRAINT ck_movimientos_tipo CHECK (tipo IN ('REPROGRAMACION', 'SUSPENSION', 'RETRASO')),
    CONSTRAINT ck_movimientos_motivo CHECK (motivo <> '')
);

CREATE INDEX ix_movimientos_cirugia ON movimientos_cirugia (cirugia_id, id);
