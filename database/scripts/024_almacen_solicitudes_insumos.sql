-- Acuerdo con Almacén del 12 de diciembre (issue #76).

-- QX-10: el material usado ya no se avisa a Almacén, así que no tiene folio de allá.
ALTER TABLE consumos_cirugia DROP CONSTRAINT ck_consumos_material;
ALTER TABLE consumos_cirugia DROP COLUMN folio_almacen;
ALTER TABLE consumos_cirugia ADD CONSTRAINT ck_consumos_material CHECK ((tipo = 'MATERIAL') = (clave_articulo IS NOT NULL));
