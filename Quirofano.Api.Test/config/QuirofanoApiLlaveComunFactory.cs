using Microsoft.AspNetCore.Hosting;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.config;

/// <summary>API con la llave común encendida, en su propia base para comparar que un rechazo no guardó nada.</summary>
public sealed class QuirofanoApiLlaveComunFactory : QuirofanoApiFactory
{
    public const string LlaveComun = ModulosFalsos.LlaveComun;

    protected override string NombreBaseDatos => "quirofano_pruebas_llave_comun";

    protected override string DatosSql => CuentasPrueba.Sql + MedicamentosPrueba.Sql;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(OpcionesLlaveComun.VariableLlave, LlaveComun);
    }
}
