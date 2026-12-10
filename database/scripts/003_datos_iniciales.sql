-- Datos iniciales del módulo (equipo.md, "Datos iniciales").
-- Las duraciones son PROVISIONALES: el equipo las define (QX-03.2).

INSERT INTO salas (clave_sala, nombre, tipo) VALUES
    ('SALA-01', 'Quirófano 1', 'GENERAL'),
    ('SALA-02', 'Quirófano 2', 'GENERAL'),
    ('SALA-03', 'Quirófano 3', 'TRAUMATOLOGIA_ORTOPEDIA'),
    ('SALA-04', 'Quirófano 4', 'GINECOOBSTETRICIA'),
    ('SALA-05', 'Quirófano 5', 'URGENCIAS');

INSERT INTO procedimientos (clave_procedimiento, nombre, especialidad, duracion_minutos) VALUES
    ('PRC-001', 'Apendicectomía', 'CIRUGIA_GENERAL', 60),
    ('PRC-002', 'Colecistectomía laparoscópica', 'CIRUGIA_GENERAL', 90),
    ('PRC-003', 'Osteosíntesis de fémur', 'TRAUMATOLOGIA_ORTOPEDIA', 120),
    ('PRC-004', 'Cesárea', 'GINECOOBSTETRICIA', 60),
    ('PRC-005', 'Legrado uterino', 'GINECOOBSTETRICIA', 30);
