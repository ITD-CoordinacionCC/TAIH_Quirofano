-- QX-05: equipo quirúrgico de cada cirugía. Cada integrante tiene un rol; la misma persona no
-- se repite con el mismo rol (QX-05.5). nombre_completo es el que dio Trabajo Social al
-- validarla (ENV-004), para mostrar el equipo sin volver a consultarlo.

ALTER TABLE equipo_quirurgico
    ADD COLUMN rol             varchar(15)  NOT NULL,
    ADD COLUMN nombre_completo varchar(150) NOT NULL,
    ADD CONSTRAINT ck_equipo_quirurgico_rol CHECK (rol IN (
        'CIRUJANO', 'AYUDANTE', 'ANESTESIOLOGO', 'INSTRUMENTISTA', 'CIRCULANTE', 'RESIDENTE', 'PERFUSIONISTA')),
    ADD CONSTRAINT uq_equipo_quirurgico_persona_rol UNIQUE (cirugia_id, personal_uuid, rol);

-- La restricción única ya indexa (cirugia_id, personal_uuid); la disponibilidad (QX-05.3) busca por persona.
DROP INDEX ix_equipo_quirurgico_cirugia_personal;
CREATE INDEX ix_equipo_quirurgico_personal ON equipo_quirurgico (personal_uuid);
