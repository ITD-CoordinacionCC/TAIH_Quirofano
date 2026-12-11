using Microsoft.AspNetCore.Hosting;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.config;

/// <summary>API con la llave común encendida, en su propia base para comparar que un rechazo no guardó nada.</summary>
public sealed class QuirofanoApiLlaveComunFactory : QuirofanoApiFactory
{
    /// <summary>Llave falsa, solo de las pruebas.</summary>
    public const string LlaveComun = "llave-comun-de-prueba-solo-para-las-pruebas-012345";

    protected override string NombreBaseDatos => "quirofano_pruebas_llave_comun";

    protected override string DatosSql => CuentasPrueba.Sql;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(OpcionesLlaveComun.VariableLlave, LlaveComun);
    }
}
