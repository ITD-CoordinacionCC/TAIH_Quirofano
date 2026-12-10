-- Cuentas que pueden pedir token en POST api/auth/token: personal del módulo (un rol QX_*)
-- y cuentas de servicio de otros módulos (rol SERVICIO, con su código de módulo).
-- Nunca se guarda el secreto: solo su hash bcrypt (pgcrypto). Las cuentas se dan de alta
-- con database/cuentas/alta-cuenta.sh; el rol de la api solo puede leer esta tabla.

CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE cuentas (
    id          bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave       uuid        NOT NULL UNIQUE DEFAULT uuidv7(),
    client_id   varchar(60) NOT NULL UNIQUE,
    secret_hash varchar(60) NOT NULL,
    rol         varchar(20) NOT NULL,
    modulo      varchar(3)  NULL,
    activa      boolean     NOT NULL DEFAULT true,
    CONSTRAINT ck_cuentas_client_id CHECK (client_id ~ '^[a-z0-9][a-z0-9-]*$'),
    CONSTRAINT ck_cuentas_rol CHECK (rol IN (
        'QX_JEFE', 'QX_CIRUJANO', 'QX_ANESTESIOLOGO', 'QX_ENFERMERIA', 'QX_APOYO',
        'QX_LIMPIEZA', 'SERVICIO')),
    CONSTRAINT ck_cuentas_modulo CHECK (modulo IN ('CE', 'URG', 'PH', 'HOS', 'FAR', 'ALM', 'TS', 'SEG')),
    CONSTRAINT ck_cuentas_servicio_modulo CHECK ((rol = 'SERVICIO') = (modulo IS NOT NULL))
);
