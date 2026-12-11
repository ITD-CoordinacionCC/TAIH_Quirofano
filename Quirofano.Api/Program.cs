using Quirofano.Api;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Infraestructura;
using Quirofano.Api.Presenters;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiServices(builder.Configuration)
    .AddPresentersServices()
    .AddInfraestructuraServices(builder.Configuration);

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(opciones =>
{
    opciones.SwaggerEndpoint($"/swagger/{DocumentosSwagger.Interna}/swagger.json", DocumentosSwagger.Interna);
    opciones.SwaggerEndpoint($"/swagger/{DocumentosSwagger.ExternaV1}/swagger.json", DocumentosSwagger.ExternaV1);
    opciones.DefaultModelsExpandDepth(-1);
});

app.UseWhen(
    contexto => !contexto.Request.Path.StartsWithSegments(Quirofano.Api.DependencyContainer.RutaSalud),
    rama => rama.UseBitacoraAccesos());
app.UseRouting();
app.UseAuthentication();
app.UseLecturaFormularioToken();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks(Quirofano.Api.DependencyContainer.RutaSalud).AllowAnonymous().DisableRateLimiting();

app.Run();

public partial class Program;
