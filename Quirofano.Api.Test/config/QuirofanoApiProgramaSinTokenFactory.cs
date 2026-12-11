using Microsoft.AspNetCore.Hosting;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.config;

/// <summary>
/// API con el programa del día abierto sin token, en su propia base. Hereda la IP de prueba, para
/// revisar en la bitácora de accesos las peticiones de cada caso.
/// </summary>
public sealed class QuirofanoApiProgramaSinTokenFactory : QuirofanoApiAccesosFactory
{
    protected override int LimiteToken => 1000;

    protected override string NombreBaseDatos => "quirofano_pruebas_sin_token";

    protected override string DatosSql => CuentasPrueba.Sql + ProgramaDiaPrueba.Sql;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(OpcionesProgramaSinToken.Variable, "true");
    }
}
