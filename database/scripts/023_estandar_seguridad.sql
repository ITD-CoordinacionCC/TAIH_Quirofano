-- Estándar de Seguridad Informática (v1.3): una persona puede tener varios roles de Quirófano y la
-- bitácora de accesos los guarda todos, separados por coma.
ALTER TABLE bitacora_accesos ALTER COLUMN rol TYPE varchar(40);

-- Las cuentas viven en Seguridad: Quirófano ya no emite tokens.
DROP TABLE cuentas;
