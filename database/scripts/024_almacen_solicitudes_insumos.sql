-- Acuerdo con Almacén del 12 de diciembre (issue #76).

-- QX-10: el material usado ya no se avisa a Almacén, así que no tiene folio de allá.
ALTER TABLE consumos_cirugia DROP CONSTRAINT ck_consumos_material;
ALTER TABLE consumos_cirugia DROP COLUMN folio_almacen;
ALTER TABLE consumos_cirugia ADD CONSTRAINT ck_consumos_material CHECK ((tipo = 'MATERIAL') = (clave_articulo IS NOT NULL));

-- QX-18: la reposición es una solicitud de insumos. El pedido se guarda con su borradorId antes de
-- llamar; mientras no tenga folio ni esté rechazado, no se sabe si Almacén lo recibió y se puede reintentar.
ALTER TABLE requisiciones_almacen
    ADD COLUMN borrador_id uuid NOT NULL UNIQUE DEFAULT uuidv7(),
    ADD COLUMN id_almacen uuid NULL,
    ADD COLUMN rechazada boolean NOT NULL DEFAULT false,
    ALTER COLUMN folio_almacen DROP NOT NULL,
    DROP COLUMN estado_almacen;

-- Las cantidades van en unidades base.
ALTER TABLE requisicion_articulos DROP COLUMN unidad;
