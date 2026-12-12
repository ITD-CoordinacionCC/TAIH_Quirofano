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
    private const int LimiteAmplio = 1000;

    public FakeTimeProvider RelojFijo { get; } = new(Reloj.Inicio);

    /// <summary>La base exclusiva de pruebas, para revisar directo lo que quedó guardado.</summary>
    public string Conexion { get; private set; } = string.Empty;

    protected virtual int LimiteGeneral => LimiteAmplio;

    /// <summary>Nombre y datos de la base; las factories que necesitan otro escenario los cambian.</summary>
    protected virtual string NombreBaseDatos => CuentasPrueba.BaseDatos;

    protected virtual string DatosSql => SalasPrueba.Sql + SolicitudesPrueba.Sql + ProgramacionPrueba.Sql + CirugiaSeguraPrueba.Sql + EquipoPrueba.Sql + VerificacionPrueba.Sql + EntregaPrueba.Sql + AnestesiaPrueba.Sql + NotaPrueba.Sql + MovimientosPrueba.Sql + SangrePrueba.Sql + EstudiosImagenPrueba.Sql + ConsumosPrueba.Sql + ProgramaDiaPrueba.Sql + BitacoraPrueba.Sql + PrioridadPrueba.Sql + MedicamentosPrueba.Sql + IncidenciasPrueba.Sql;

    public async Task InitializeAsync() => Conexion = await BaseDatosPruebas.PrepararAsync(NombreBaseDatos, DatosSql);

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Escritura", Conexion);
        builder.UseSetting("ConnectionStrings:Lectura", Conexion);
        builder.UseSetting("LimitePeticiones:General:Limite", LimiteGeneral.ToString(CultureInfo.InvariantCulture));
        builder.ConfigureServices(servicios => servicios.AddSingleton<TimeProvider>(RelojFijo));
        ModulosFalsos.Configurar(builder);
        TokenSeguridad.Configurar(builder);
    }
}
