using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.config;

public class QuirofanoApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string LlavePrueba = "llave-de-prueba-solo-para-las-pruebas-0123456789";
    private const int LimiteAmplio = 1000;
    private string conexion = string.Empty;

    public FakeTimeProvider RelojFijo { get; } = new(Reloj.Inicio);

    protected virtual int LimiteToken => LimiteAmplio;

    protected virtual int LimiteGeneral => LimiteAmplio;

    protected virtual int LimiteTokenPorIp => LimiteAmplio;

    public async Task InitializeAsync() => conexion = await BaseDatosPruebas.PrepararAsync(CuentasPrueba.BaseDatos, CuentasPrueba.Sql + SalasPrueba.Sql + SolicitudesPrueba.Sql + ProgramacionPrueba.Sql + CirugiaSeguraPrueba.Sql + EquipoPrueba.Sql + VerificacionPrueba.Sql + EntregaPrueba.Sql + AnestesiaPrueba.Sql + NotaPrueba.Sql + MovimientosPrueba.Sql + SangrePrueba.Sql + EstudiosImagenPrueba.Sql + ConsumosPrueba.Sql + ProgramaDiaPrueba.Sql + BitacoraPrueba.Sql);

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Escritura", conexion);
        builder.UseSetting("ConnectionStrings:Lectura", conexion);
        builder.UseSetting("Jwt:Llave", LlavePrueba);
        builder.UseSetting("LimitePeticiones:Token:Limite", LimiteToken.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("LimitePeticiones:General:Limite", LimiteGeneral.ToString(CultureInfo.InvariantCulture));
        builder.UseSetting("LimitePeticiones:TokenPorIp:Limite", LimiteTokenPorIp.ToString(CultureInfo.InvariantCulture));
        builder.ConfigureServices(servicios => servicios.AddSingleton<TimeProvider>(RelojFijo));
        ModulosFalsos.Configurar(builder);
    }
}
