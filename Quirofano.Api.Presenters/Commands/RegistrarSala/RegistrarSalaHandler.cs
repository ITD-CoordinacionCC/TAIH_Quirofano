using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarSala;

public sealed class RegistrarSalaHandler(IConexiones conexiones, ISalasRepository salas)
    : IRequestHandler<RegistrarSalaCommand, Resultado<SalaResponse>>
{
    public async Task<Resultado<SalaResponse>> Handle(RegistrarSalaCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasSala.ValidarRegistro(command.ClaveSala, command.Nombre, command.Tipo, command.Estado);
        if (errores.Count > 0)
        {
            return Resultado<SalaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        var sala = new Sala
        {
            ClaveSala = command.ClaveSala!.Trim(),
            Nombre = command.Nombre!.Trim(),
            Tipo = command.Tipo!,
            Estado = command.Estado!,
        };
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var registrada = await salas.RegistrarAsync(conexion, sala, cancelacion);

        return registrada is null
            ? Resultado<SalaResponse>.Fallo(TipoFalla.Duplicado, [Duplicada(sala.ClaveSala)])
            : Resultado<SalaResponse>.Exito(ReglasSala.ARespuesta(registrada));
    }

    private static ErrorResultado Duplicada(string claveSala) =>
        new(CodigosError.SalaDuplicada, string.Format(CultureInfo.InvariantCulture, Mensajes.SalaDuplicada, claveSala));
}
