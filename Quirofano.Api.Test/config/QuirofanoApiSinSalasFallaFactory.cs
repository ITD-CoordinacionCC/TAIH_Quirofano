using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.Fallas;

namespace Quirofano.Api.Test.config;

/// <summary>La API sin salas libres cuyo repositorio de cirugías falla a mitad del guardado (rollback del retraso).</summary>
public sealed class QuirofanoApiSinSalasFallaFactory : QuirofanoApiSinSalasFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(servicios => servicios.AddScoped<ICirugiasRepository, CirugiasRepositoryQueFalla>());
    }
}
