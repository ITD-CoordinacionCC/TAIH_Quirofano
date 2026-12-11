-- QX-18: pedidos de reposición de material e instrumental que el jefe de quirófano hace a
-- Almacén (ENV-011). Se guardan solo si Almacén los recibe, con el folio que da. La clave es la
-- claveOrigen que recibe Almacén; folioReferencia va en null porque es reposición del área.

CREATE TABLE requisiciones_almacen (
    id               bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave            uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    solicitante_uuid uuid         NOT NULL,
    folio_almacen    varchar(60)  NOT NULL UNIQUE,
    estado_almacen   varchar(20)  NOT NULL,
    responsable      varchar(60)  NOT NULL,
    registrada_en    timestamp(0) NOT NULL,
    CONSTRAINT ck_requisiciones_folio CHECK (folio_almacen <> ''),
    CONSTRAINT ck_requisiciones_estado CHECK (estado_almacen <> ''),
    CONSTRAINT ck_requisiciones_responsable CHECK (responsable <> '')
);

CREATE TABLE requisicion_articulos (
    id             bigint      GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    requisicion_id bigint      NOT NULL REFERENCES requisiciones_almacen (id),
    clave_articulo varchar(30) NOT NULL,
    cantidad       integer     NOT NULL,
    unidad         varchar(15) NOT NULL,
    CONSTRAINT uq_requisicion_articulo UNIQUE (requisicion_id, clave_articulo),
    CONSTRAINT ck_requisicion_articulos_clave CHECK (clave_articulo <> ''),
    CONSTRAINT ck_requisicion_articulos_cantidad CHECK (cantidad BETWEEN 1 AND 9999),
    CONSTRAINT ck_requisicion_articulos_unidad CHECK (unidad <> '')
);

CREATE INDEX ix_requisiciones_registrada_en ON requisiciones_almacen (registrada_en DESC, id DESC);
