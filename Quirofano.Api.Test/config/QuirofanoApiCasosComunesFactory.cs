using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.config;

/// <summary>Base propia de los casos comunes: así se puede comparar completa antes y después de un rechazo.</summary>
public sealed class QuirofanoApiCasosComunesFactory : QuirofanoApiFactory
{
    protected override string NombreBaseDatos => CasosComunesPrueba.BaseDatos;

    protected override string DatosSql => CuentasPrueba.Sql + CasosComunesPrueba.Sql;
}
