-- QX-01: salas quirúrgicas.
-- clave_sala es la clave de negocio que usan la API y los otros módulos (SALA-01, SALA-02...).

CREATE TABLE salas (
    id          bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave       uuid        NOT NULL UNIQUE DEFAULT uuidv7(),
    clave_sala  varchar(10) NOT NULL UNIQUE,
    nombre      varchar(80) NOT NULL,
    tipo        varchar(25) NOT NULL,
    estado      varchar(20) NOT NULL DEFAULT 'DISPONIBLE',
    CONSTRAINT ck_salas_clave_sala CHECK (clave_sala <> ''),
    CONSTRAINT ck_salas_nombre CHECK (nombre <> ''),
    CONSTRAINT ck_salas_tipo CHECK (tipo IN (
        'GENERAL', 'TRAUMATOLOGIA_ORTOPEDIA', 'GINECOOBSTETRICIA', 'URGENCIAS')),
    CONSTRAINT ck_salas_estado CHECK (estado IN (
        'DISPONIBLE', 'EN_USO', 'EN_LIMPIEZA', 'EN_MANTENIMIENTO', 'FUERA_DE_SERVICIO'))
);
