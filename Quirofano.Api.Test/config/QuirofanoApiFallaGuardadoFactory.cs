using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.Fallas;

namespace Quirofano.Api.Test.config;

/// <summary>API cuyos repositorios de solicitudes, de cirugías, de cirugía segura, del equipo y de la verificación fallan a mitad del guardado (rollback).</summary>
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
        });
    }
}
