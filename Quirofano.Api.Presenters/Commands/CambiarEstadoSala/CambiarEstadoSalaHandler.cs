using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.CambiarEstadoSala;

public sealed class CambiarEstadoSalaHandler(IConexiones conexiones, ISalasRepository salas)
    : IRequestHandler<CambiarEstadoSalaCommand, Resultado<SalaResponse>>
{
    public async Task<Resultado<SalaResponse>> Handle(CambiarEstadoSalaCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasSala.ValidarEstado(command.Estado);
        if (errores.Count > 0)
        {
            return Resultado<SalaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        if (!ReglasSala.ClaveCabe(command.ClaveSala))
        {
            return NoEncontrada(command.ClaveSala);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var sala = await salas.CambiarEstadoAsync(conexion, command.ClaveSala, command.Estado!, cancelacion);

        return sala is null ? NoEncontrada(command.ClaveSala) : Resultado<SalaResponse>.Exito(ReglasSala.ARespuesta(sala));
    }

    private static Resultado<SalaResponse> NoEncontrada(string claveSala) =>
        Resultado<SalaResponse>.Fallo(TipoFalla.NoEncontrado, [ReglasSala.SalaNoEncontrada(claveSala)]);
}
