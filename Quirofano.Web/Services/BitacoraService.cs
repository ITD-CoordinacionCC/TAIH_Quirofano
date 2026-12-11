using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/bitacora (QX-15).</summary>
public sealed class BitacoraService(HttpClient cliente) : ClienteApi(cliente)
{
    /// <summary>QX-15.6: sin fecha, la API da el reporte de hoy. Los filtros van escapados en el query string.</summary>
    public Task<ResultadoApi<BitacoraModel>> ConsultarAsync(
        string? fecha, string? claveSala, string? equipo, string? tipo, CancellationToken cancelacion)
    {
        var filtros = new List<(string Nombre, string? Valor)> { ("fecha", fecha), ("claveSala", claveSala), ("equipo", equipo), ("tipo", tipo) }
            .Where(f => !string.IsNullOrWhiteSpace(f.Valor))
            .Select(f => $"{f.Nombre}={Uri.EscapeDataString(f.Valor!)}")
            .ToList();
        var consulta = filtros.Count == 0 ? string.Empty : "?" + string.Join('&', filtros);
        return EnviarAsync<BitacoraModel>(new HttpRequestMessage(HttpMethod.Get, $"{Constantes.RutaBitacora}{consulta}"), cancelacion);
    }

    /// <summary>QX-15.1: registra la acción; el responsable es el usuario de la sesión.</summary>
    public Task<ResultadoApi<AccionBitacoraModel>> RegistrarAsync(AccionBitacoraForm accion, CancellationToken cancelacion) =>
        EnviarAsync<AccionBitacoraModel>(new HttpRequestMessage(HttpMethod.Post, Constantes.RutaBitacora)
        {
            Content = Cuerpo(Constantes.TipoAccionBitacora, new Accion(
                accion.Tipo, Vacio(accion.ClaveSala), Vacio(accion.ClaveArticulo), Vacio(accion.NumeroInventario), Vacio(accion.Observaciones))),
        }, cancelacion);

    private static string? Vacio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto;

    private sealed record Accion(string? Tipo, string? ClaveSala, string? ClaveArticulo, string? NumeroInventario, string? Observaciones);
}
