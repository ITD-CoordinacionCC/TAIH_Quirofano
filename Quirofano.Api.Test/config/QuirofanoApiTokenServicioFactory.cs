using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.config;

/// <summary>Reloj y base propios: estas pruebas adelantan la hora para que venza el token de servicio.</summary>
public sealed class QuirofanoApiTokenServicioFactory : QuirofanoApiFactory
{
    protected override string NombreBaseDatos => "quirofano_pruebas_token_servicio";

    protected override string DatosSql => CuentasPrueba.Sql + EquipoPrueba.Sql;
}
