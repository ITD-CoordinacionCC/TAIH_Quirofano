-- QX-11: pedidos urgentes de sangre durante la cirugía, además de la reserva (ENV-008). Cada
-- pedido tiene su propio folio de Banco de Sangre; su clave es el uidSolicitudOrigen que se manda
-- y el uidCancelacionOrigen con que se libera al suspender o cancelar la cirugía (QX-04, ENV-007).

CREATE TABLE pedidos_sangre_adicionales (
    id                 bigint       GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave              uuid         NOT NULL UNIQUE DEFAULT uuidv7(),
    cirugia_id         bigint       NOT NULL REFERENCES cirugias (id),
    componente         varchar(30)  NOT NULL,
    unidades           smallint     NOT NULL,
    folio_banco_sangre varchar(40)  NOT NULL,
    responsable        varchar(60)  NOT NULL,
    solicitado_en      timestamp(0) NOT NULL,
    CONSTRAINT ck_pedidos_sangre_componente CHECK (
        componente IN ('ERITROCITOS', 'PLASMA_FRESCO_CONGELADO', 'PLAQUETAS', 'CRIOPRECIPITADO')),
    CONSTRAINT ck_pedidos_sangre_unidades CHECK (unidades BETWEEN 1 AND 20),
    CONSTRAINT ck_pedidos_sangre_textos CHECK (folio_banco_sangre <> '' AND responsable <> '')
);

CREATE INDEX ix_pedidos_sangre_cirugia ON pedidos_sangre_adicionales (cirugia_id, id);
