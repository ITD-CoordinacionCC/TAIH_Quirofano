using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Infraestructura.services;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.Fallas;

namespace Quirofano.Api.Test.config;

/// <summary>
/// API cuyos repositorios de solicitudes, de cirugías, de cirugía segura, del equipo, de la
/// verificación, de la anestesia y de la nota postoperatoria fallan a mitad del guardado
/// (rollback), y cuya consulta a los otros módulos de la verificación deja que la cirugía cambie
/// mientras responden.
/// </summary>
public sealed class QuirofanoApiFallaGuardadoFactory : QuirofanoApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(servicios =>
        {
            servicios.AddScoped<ISolicitudesRepository, SolicitudesRepositoryQueFalla>();
            servicios.AddScoped<ICirugiasRepository, CirugiasRepositoryQueFalla>();
            servicios.AddScoped<ICirugiaSeguraRepository, CirugiaSeguraRepositoryQueFalla>();
            servicios.AddScoped<IEquipoQuirurgicoRepository, EquipoQuirurgicoRepositoryQueFalla>();
            servicios.AddScoped<IVerificacionRepository, VerificacionRepositoryQueFalla>();
            servicios.AddScoped<IAnestesiaRepository, AnestesiaRepositoryQueFalla>();
            servicios.AddScoped<INotaPostoperatoriaRepository, NotaPostoperatoriaRepositoryQueFalla>();
            servicios.AddScoped<AntecedentesPreoperatoriosService>();
            servicios.AddScoped<IAntecedentesPreoperatorios, AntecedentesQueCambianLaCirugia>();
        });
    }
}
