using Quirofano.Api;
using Quirofano.Api.Infraestructura;
using Quirofano.Api.Presenters;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiServices()
    .AddPresentersServices()
    .AddInfraestructuraServices();

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks(Quirofano.Api.DependencyContainer.RutaSalud).AllowAnonymous();

app.Run();

public partial class Program;
