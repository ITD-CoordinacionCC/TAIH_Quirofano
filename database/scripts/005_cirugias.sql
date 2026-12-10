-- QX-01.6 y QX-01.7: el acceso a una sala se autoriza al personal asignado a la cirugía que se
-- hace en ella. Estas tablas tienen solo lo que ese acceso necesita; QX-03 (programar) y QX-05
-- (asignar el equipo) agregan sus columnas.
-- personal_uuid es la clave pública del personal en Trabajo Social (ENV-004), sin llave foránea.

CREATE TABLE cirugias (
    id      bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave   uuid        NOT NULL UNIQUE DEFAULT uuidv7(),
    folio   varchar(20) NOT NULL UNIQUE,
    sala_id bigint      NOT NULL REFERENCES salas (id),
    estado  varchar(15) NOT NULL DEFAULT 'PROGRAMADA',
    CONSTRAINT ck_cirugias_folio CHECK (folio <> ''),
    CONSTRAINT ck_cirugias_estado CHECK (estado IN (
        'PROGRAMADA', 'EN_PREPARACION', 'EN_CURSO', 'TERMINADA', 'SUSPENDIDA', 'CANCELADA'))
);

CREATE INDEX ix_cirugias_sala_id ON cirugias (sala_id);

CREATE TABLE equipo_quirurgico (
    id            bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave         uuid   NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id    bigint NOT NULL REFERENCES cirugias (id),
    personal_uuid uuid   NOT NULL
);

CREATE INDEX ix_equipo_quirurgico_cirugia_personal ON equipo_quirurgico (cirugia_id, personal_uuid);
