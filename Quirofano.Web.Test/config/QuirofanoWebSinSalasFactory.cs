namespace Quirofano.Web.Test.config;

/// <summary>Web contra una API con base propia donde todas las salas están fuera de servicio: no hay sala libre (QX-21.2).</summary>
public sealed class QuirofanoWebSinSalasFactory()
    : QuirofanoWebFactory(new QuirofanoApiPruebasFactory("quirofano_web_pruebas_sin_salas", "UPDATE salas SET estado = 'FUERA_DE_SERVICIO';"));
