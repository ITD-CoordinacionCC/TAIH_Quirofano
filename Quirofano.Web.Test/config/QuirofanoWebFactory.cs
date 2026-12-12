using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Quirofano.Api.Test.Helpers;
using Quirofano.Web.Services;
using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.config;

public class QuirofanoWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly QuirofanoApiPruebasFactory api;

    public QuirofanoWebFactory() : this(new QuirofanoApiPruebasFactory())
    {
    }

    /// <summary>Para las factories derivadas que usan otra base de la API.</summary>
    protected QuirofanoWebFactory(QuirofanoApiPruebasFactory api) => this.api = api;

    public HttpClient CrearCliente(string direccion = "https://localhost") => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri(direccion),
    });

    public async Task InitializeAsync() => await api.PrepararAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>Handler con el que el cliente tipado llega a la API: por defecto, su servidor de pruebas.</summary>
    protected virtual HttpMessageHandler CrearHandlerApi() => api.Server.CreateHandler();

    /// <summary>Ajustes extra de las factories derivadas.</summary>
    protected virtual void ConfigurarAjustes(IWebHostBuilder builder)
    {
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Api:Url", "http://localhost/");
        builder.UseSetting("Seguridad:Url", SeguridadWebFalsa.Url);
        builder.UseSetting("Seguridad:ClientSecret", TokenSeguridad.SecretoCliente);
        ConfigurarAjustes(builder);
        builder.ConfigureTestServices(servicios =>
        {
            servicios.AddSingleton<TimeProvider>(new FakeTimeProvider(Reloj.Inicio));
            SeguridadWebFalsa.Configurar(servicios);
            servicios.AddHttpClient<SalasService>().ConfigurePrimaryHttpMessageHandler(CrearHandlerApi);
            servicios.AddHttpClient<BitacoraService>().ConfigurePrimaryHttpMessageHandler(CrearHandlerApi);
            servicios.AddHttpClient<RequisicionesService>().ConfigurePrimaryHttpMessageHandler(CrearHandlerApi);
            servicios.AddHttpClient<SolicitudesService>().ConfigurePrimaryHttpMessageHandler(CrearHandlerApi);
            servicios.AddHttpClient<CirugiasService>().ConfigurePrimaryHttpMessageHandler(CrearHandlerApi);
        });
    }
}
