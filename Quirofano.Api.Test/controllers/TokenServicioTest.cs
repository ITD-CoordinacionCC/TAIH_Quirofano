using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>El token de servicio con el que Quirófano llama a otros módulos, pedido a Seguridad.</summary>
public class TokenServicioTest(QuirofanoApiTokenServicioFactory factory) : IClassFixture<QuirofanoApiTokenServicioFactory>
{
    /// <summary>
    /// Se pide una vez y se reutiliza hasta poco antes de que venza. Dos llamadas a Trabajo Social
    /// separadas por esos segundos: cuántas veces se pidió el token.
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(3500, 1)]
    [InlineData(3541, 2)]
    public async Task Token_SeGuardaYSeRenuevaAntesDeVencer(int segundosEntreLlamadas, int pedidos)
    {
        var seguridad = new SeguridadContada();
        using var api = Api(seguridad);

        await AsignarAsync(api);
        factory.RelojFijo.Advance(TimeSpan.FromSeconds(segundosEntreLlamadas));
        await AsignarAsync(api);

        Assert.Equal(pedidos, seguridad.Pedidos);
    }

    /// <summary>Sin token no se puede llamar al otro módulo: es su falla (503) y no se guarda nada.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("500|")]
    [InlineData("200|no es json")]
    [InlineData("200|{}")]
    public async Task Seguridad_SinRespuestaUtil_503(string? respuesta)
    {
        using var api = Api(new SeguridadContada { Respuesta = respuesta });
        using var jefe = await ApiCliente.CrearConTokenAsync(api, CuentasPrueba.EquipoJefe);

        using var asignacion = await jefe.PostAsync(
            Rutas.Equipo(EquipoPrueba.SinCambios), ApiCliente.CuerpoIntegrante(Guid.CreateVersion7().ToString(), RolesEquipo.Ayudante));

        await ErroresEsperados.AfirmarAsync(asignacion, HttpStatusCode.ServiceUnavailable, CodigosError.TrabajoSocialNoDisponible);
        Assert.Empty(await ApiCliente.EquipoAsync(factory, EquipoPrueba.SinCambios));
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Api(SeguridadContada seguridad) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(servicios =>
            servicios.AddHttpClient("Seguridad").ConfigurePrimaryHttpMessageHandler(() => seguridad)));

    /// <summary>Asignar a alguien que Trabajo Social no conoce: lo consulta y no guarda nada.</summary>
    private static async Task AsignarAsync(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> api)
    {
        using var jefe = await ApiCliente.CrearConTokenAsync(api, CuentasPrueba.EquipoJefe);
        using var respuesta = await jefe.PostAsync(
            Rutas.Equipo(EquipoPrueba.SinCambios),
            ApiCliente.CuerpoIntegrante(ModulosFalsos.PersonalNoExiste, RolesEquipo.Ayudante));
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    /// <summary>Cuenta los pedidos; con Respuesta "código|cuerpo" responde eso, y con null no hay conexión.</summary>
    private sealed class SeguridadContada : DelegatingHandler
    {
        public SeguridadContada()
            : base(new SeguridadFalsa())
        {
        }

        public int Pedidos { get; private set; }

        public string? Respuesta { get; init; } = string.Empty;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Pedidos++;
            if (Respuesta is null)
            {
                throw new HttpRequestException("Sin conexión con Seguridad.");
            }

            if (Respuesta.Split('|') is [var codigo, var cuerpo])
            {
                var estado = (HttpStatusCode)int.Parse(codigo);
                return Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(cuerpo) });
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
