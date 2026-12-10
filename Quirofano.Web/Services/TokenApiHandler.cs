using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Agrega a cada llamada a /api/interna el JWT guardado en la cookie de sesión.</summary>
public sealed class TokenApiHandler(IHttpContextAccessor accesoContexto) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await accesoContexto.HttpContext!.GetTokenAsync(Constantes.NombreTokenApi);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
