-- Estándar de Seguridad Informática (v1.3): sus tokens traen roles de todos los módulos, y
-- algunos (IMG_PERSONAL_IMAGENOLOGIA) no caben en la columna anterior de la bitácora de accesos.
ALTER TABLE bitacora_accesos ALTER COLUMN rol TYPE varchar(40);

-- Las cuentas viven en Seguridad: Quirófano ya no emite tokens.
DROP TABLE cuentas;
