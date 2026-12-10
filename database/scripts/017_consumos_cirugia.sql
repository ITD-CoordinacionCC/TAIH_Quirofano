-- QX-10: consumos de la cirugía que registra la circulante. El material se avisa a Almacén
-- (ENV-012) y queda con su folio; cada unidad de sangre se avisa a Banco de Sangre como
-- TRANSFUNDIDA (ENV-009); los medicamentos solo se registran aquí. La clave es la claveOrigen
-- (Almacén) o el idOperacionOrigen (Banco de Sangre). Una unidad de sangre se registra una vez.

CREATE TABLE consumos_cirugia (
    id              bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave           uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id      bigint       NOT NULL REFERENCES cirugias (id),
    tipo            varchar(15)  NOT NULL,
    clave_articulo  varchar(30)  NULL,
    descripcion     varchar(100) NULL,
    cantidad        smallint     NOT NULL,
    folio_entrega   varchar(40)  NULL,
    unidad_uid      uuid         NULL UNIQUE,
    folio_almacen   varchar(60)  NULL,
    circulante_uuid uuid         NOT NULL,
    responsable     varchar(60)  NOT NULL,
    registrado_en   timestamp(0) NOT NULL,
    CONSTRAINT ck_consumos_tipo CHECK (tipo IN ('MATERIAL', 'MEDICAMENTO', 'SANGRE')),
    CONSTRAINT ck_consumos_cantidad CHECK (cantidad BETWEEN 1 AND 999),
    CONSTRAINT ck_consumos_material CHECK ((tipo = 'MATERIAL') = (clave_articulo IS NOT NULL AND folio_almacen IS NOT NULL)),
    CONSTRAINT ck_consumos_medicamento CHECK ((tipo = 'MEDICAMENTO') = (descripcion IS NOT NULL)),
    CONSTRAINT ck_consumos_sangre CHECK (
        (tipo = 'SANGRE') = (folio_entrega IS NOT NULL AND unidad_uid IS NOT NULL) AND (tipo <> 'SANGRE' OR cantidad = 1)),
    CONSTRAINT ck_consumos_responsable CHECK (responsable <> '')
);

CREATE INDEX ix_consumos_cirugia ON consumos_cirugia (cirugia_id, id);
