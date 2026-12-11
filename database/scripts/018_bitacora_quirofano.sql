-- QX-15: bitácora de acciones del quirófano. Las limpiezas cambian el estado de la sala; el
-- mantenimiento y las fallas, el del equipo. Cada pieza de equipo se identifica con su número de
-- inventario de Almacén (INV-ALM-000001) y guarda la clave de su catálogo, que valida Almacén
-- (ENV-013); se registra aquí la primera vez que entra a la bitácora.

CREATE TABLE equipos_medicos (
    id                bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave             uuid        NOT NULL UNIQUE DEFAULT uuidv7(),
    numero_inventario varchar(14) NOT NULL UNIQUE,
    clave_articulo    varchar(30) NOT NULL,
    estado            varchar(20) NOT NULL,
    CONSTRAINT ck_equipos_inventario CHECK (numero_inventario ~ '^INV-ALM-[0-9]{6}$'),
    CONSTRAINT ck_equipos_clave_articulo CHECK (clave_articulo <> ''),
    CONSTRAINT ck_equipos_estado CHECK (estado IN ('DISPONIBLE', 'EN_MANTENIMIENTO', 'FUERA_DE_SERVICIO'))
);

CREATE TABLE bitacora_acciones (
    id                bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave             uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    tipo              varchar(20)  NOT NULL,
    sala_id           bigint       NULL REFERENCES salas (id),
    clave_articulo    varchar(30)  NULL,
    equipo_id         bigint       NULL REFERENCES equipos_medicos (id),
    observaciones     varchar(200) NULL,
    estado_resultante varchar(20)  NULL,
    responsable       varchar(60)  NOT NULL,
    registrada_en     timestamp(0) NOT NULL,
    CONSTRAINT ck_bitacora_tipo CHECK (tipo IN ('LIMPIEZA_RUTINA', 'LIMPIEZA_A_FONDO', 'FIN_LIMPIEZA', 'ESTERILIZACION',
        'MANTENIMIENTO_EQUIPO', 'FALLA_EQUIPO', 'FIN_MANTENIMIENTO')),
    CONSTRAINT ck_bitacora_sala CHECK (
        (tipo IN ('LIMPIEZA_RUTINA', 'LIMPIEZA_A_FONDO', 'FIN_LIMPIEZA')) = (sala_id IS NOT NULL)),
    CONSTRAINT ck_bitacora_equipo CHECK (
        (tipo IN ('MANTENIMIENTO_EQUIPO', 'FALLA_EQUIPO', 'FIN_MANTENIMIENTO')) = (equipo_id IS NOT NULL)),
    CONSTRAINT ck_bitacora_articulo CHECK (
        (tipo IN ('ESTERILIZACION', 'MANTENIMIENTO_EQUIPO', 'FALLA_EQUIPO', 'FIN_MANTENIMIENTO')) = (clave_articulo IS NOT NULL)),
    CONSTRAINT ck_bitacora_estado CHECK ((tipo = 'ESTERILIZACION') = (estado_resultante IS NULL)),
    CONSTRAINT ck_bitacora_responsable CHECK (responsable <> '')
);

CREATE INDEX ix_bitacora_registrada_en ON bitacora_acciones (registrada_en, id);
