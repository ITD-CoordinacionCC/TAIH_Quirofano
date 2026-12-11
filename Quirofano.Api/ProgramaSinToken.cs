using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api;

/// <summary>Provisional: ver <see cref="OpcionesProgramaSinToken"/>.</summary>
public static class ProgramaSinToken
{
    /// <summary>
    /// Verdadero si está encendido, la petición es al programa del día externo y no trae el
    /// encabezado Authorization. Con ese encabezado, aunque sea inválido, vale la regla normal.
    /// </summary>
    public static bool Aplica(HttpContext contexto) =>
        contexto.RequestServices.GetRequiredService<IOptions<OpcionesProgramaSinToken>>().Value.Activo
        && !contexto.Request.Headers.ContainsKey(HeaderNames.Authorization)
        && contexto.GetEndpoint()?.Metadata.GetMetadata<AuthorizeAttribute>()?.Policy == Politicas.ConsultarPrograma;
}
