using MediatR;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Presenters.Commands.RegistrarAcceso;

/// <summary>
/// Guarda la petición en la bitácora de accesos con la hora local del hospital. El método y la
/// ruta los escribe quien hace la petición, así que se recortan al tamaño de su columna.
/// </summary>
public sealed class RegistrarAccesoHandler(IConexiones conexiones, IAccesosRepository accesos, IHoraLocal hora)
    : IRequestHandler<RegistrarAccesoCommand>
{
    public async Task Handle(RegistrarAccesoCommand command, CancellationToken cancelacion)
    {
        var acceso = new AccesoApi
        {
            Fecha = hora.Ahora(),
            Usuario = command.Usuario,
            Rol = Unir(command.Roles, AccesoApi.ColumnaRol.Tamano),
            Metodo = Recortar(command.Metodo, AccesoApi.ColumnaMetodo.Tamano),
            Ruta = Recortar(command.Ruta, AccesoApi.ColumnaRuta.Tamano),
            CodigoRespuesta = command.CodigoRespuesta,
            Ip = command.Ip,
        };
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await accesos.InsertarAsync(conexion, acceso, cancelacion);
    }

    /// <summary>Los roles separados por coma, solo los que caben completos; null si no hay ninguno.</summary>
    private static string? Unir(List<string> roles, int tamano)
    {
        var texto = string.Join(',', roles);
        if (texto.Length > tamano)
        {
            texto = texto[..Math.Max(texto.LastIndexOf(',', tamano), 0)];
        }

        return texto.Length == 0 ? null : texto;
    }

    private static string Recortar(string texto, int tamano) => texto[..Math.Min(texto.Length, tamano)];
}
