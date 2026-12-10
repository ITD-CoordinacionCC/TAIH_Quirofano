-- QX-04: reprogramar, suspender o cancelar una cirugía. La reprogramación y la suspensión quedan
-- en movimientos_cirugia, que el módulo de origen ve como ultimoMovimiento (REC-001). La
-- cancelación deja su motivo en la cirugía; la solicitud pasa a CANCELADA.

ALTER TABLE cirugias
    ADD COLUMN motivo_cancelacion varchar(30) NULL,
    ADD CONSTRAINT ck_cirugias_motivo_cancelacion CHECK ((estado = 'CANCELADA') = (motivo_cancelacion IS NOT NULL));
