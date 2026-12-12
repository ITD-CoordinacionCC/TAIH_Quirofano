extern alias api;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Test.BaseDatos;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.config;

/// <summary>Servidor de pruebas de la API al que se conectan los clientes HTTP de la Web.</summary>
public sealed class QuirofanoApiPruebasFactory(string nombreBase = CuentasWebPrueba.BaseDatos, string sqlExtra = "")
    : WebApplicationFactory<api::Program>
{
    private const string LlavePrueba = "llave-de-prueba-solo-para-las-pruebas-web-0123456789";
    private const string LimiteAmplio = "1000";
    private string conexion = string.Empty;

    public async Task PrepararAsync() =>
        conexion = await BaseDatosPruebas.PrepararAsync(nombreBase, CuentasWebPrueba.Sql + SalasWebPrueba.Sql + SolicitudesWebPrueba.Sql + CirugiaSeguraWebPrueba.Sql + EquipoWebPrueba.Sql + VerificacionWebPrueba.Sql + EntregaWebPrueba.Sql + AnestesiaWebPrueba.Sql + NotaWebPrueba.Sql + ProgramacionWebPrueba.Sql + SangreWebPrueba.Sql + ImagenWebPrueba.Sql + ConsumosWebPrueba.Sql + ProgramaDiaWebPrueba.Sql + BitacoraWebPrueba.Sql + PrioridadWebPrueba.Sql + MedicamentosWebPrueba.Sql + IncidenciasWebPrueba.Sql + RecorridoWebPrueba.Sql + GuiaWebPrueba.Sql + sqlExtra);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Escritura", conexion);
        builder.UseSetting("ConnectionStrings:Lectura", conexion);
        builder.UseSetting("Jwt:Llave", LlavePrueba);
        builder.UseSetting("LimitePeticiones:Token:Limite", LimiteAmplio);
        builder.UseSetting("LimitePeticiones:TokenPorIp:Limite", LimiteAmplio);
        // Las pruebas comparten cuentas y cada página de cirugía hace varias llamadas.
        builder.UseSetting("LimitePeticiones:General:Limite", LimiteAmplio);
        builder.ConfigureServices(servicios => servicios.AddSingleton<TimeProvider>(new FakeTimeProvider(Reloj.Inicio)));
        ModulosFalsos.Configurar(builder);
        TokenSeguridad.Configurar(builder);
    }
}
