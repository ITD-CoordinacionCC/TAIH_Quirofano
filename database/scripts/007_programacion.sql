-- QX-03: programar una solicitud. Cada cirugía nace de una solicitud, con su sala y su horario.
-- folio_banco_sangre y folio_reserva_cama son los folios que dan Banco de Sangre (ENV-006) y
-- Piso (ENV-014); folio_reserva_cama queda en null si el paciente ya estaba hospitalizado.
-- La hora es local del hospital, sin zona, como la reciben los módulos de origen.

-- btree_gist permite combinar la igualdad de la sala con el traslape de horarios en un EXCLUDE.
CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE SEQUENCE cirugias_folio_seq;

ALTER TABLE cirugias
    ADD COLUMN solicitud_id       bigint       NOT NULL UNIQUE REFERENCES solicitudes_cirugia (id),
    ADD COLUMN inicio_programado  timestamp(0) NOT NULL,
    ADD COLUMN fin_programado     timestamp(0) NOT NULL,
    ADD COLUMN folio_banco_sangre varchar(40)  NULL,
    ADD COLUMN folio_reserva_cama varchar(30)  NULL,
    ADD CONSTRAINT ck_cirugias_horario CHECK (fin_programado > inicio_programado),
    -- QX-03.3: dos cirugías activas no pueden ocupar la misma sala al mismo tiempo. La base lo
    -- garantiza aunque dos personas programen a la vez.
    ADD CONSTRAINT ex_cirugias_sala_horario EXCLUDE USING gist (
        sala_id WITH =,
        tsrange(inicio_programado, fin_programado) WITH &&
    ) WHERE (estado IN ('PROGRAMADA', 'EN_PREPARACION', 'EN_CURSO'));
