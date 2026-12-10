-- QX-03.2: catálogo de procedimientos con su duración estándar.
-- clave_procedimiento es la clave que usan los otros módulos (REC-001: PRC-001, PRC-002...).

CREATE TABLE procedimientos (
    id                  bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave               uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    clave_procedimiento varchar(15)  NOT NULL UNIQUE,
    nombre              varchar(150) NOT NULL,
    especialidad        varchar(25)  NOT NULL,
    duracion_minutos    smallint     NOT NULL,
    CONSTRAINT ck_procedimientos_clave_procedimiento CHECK (clave_procedimiento <> ''),
    CONSTRAINT ck_procedimientos_nombre CHECK (nombre <> ''),
    CONSTRAINT ck_procedimientos_especialidad CHECK (especialidad IN (
        'CIRUGIA_GENERAL', 'TRAUMATOLOGIA_ORTOPEDIA', 'GINECOOBSTETRICIA')),
    CONSTRAINT ck_procedimientos_duracion_minutos CHECK (duracion_minutos BETWEEN 1 AND 1440)
);
