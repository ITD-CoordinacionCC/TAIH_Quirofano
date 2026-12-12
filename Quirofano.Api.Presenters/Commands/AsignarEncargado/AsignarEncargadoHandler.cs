using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarEncargado;

/// <summary>Un nuevo encargado reemplaza al anterior mientras la cirugía siga programada.</summary>
public sealed class AsignarEncargadoHandler(IConexiones conexiones, IVerificacionRepository verificaciones, IEquipoQuirurgicoRepository equipos)
    : IRequestHandler<AsignarEncargadoCommand, Resultado<EncargadoVerificacionResponse>>
{
    public async Task<Resultado<EncargadoVerificacionResponse>> Handle(AsignarEncargadoCommand command, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await verificaciones.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<EncargadoVerificacionResponse>(command.FolioCirugia);
        }

        var equipo = await equipos.ConsultarAsync(conexion, transaccion, cirugia.Id, cancelacion);
        var elegido = ReglasVerificacion.Candidatos(equipo)
            .Find(candidato => Guid.TryParse(command.PersonalUuid, out var uuid) && candidato.PersonalUuid == uuid);
        var rechazo = ReglasVerificacion.ValidarEstado<EncargadoVerificacionResponse>(cirugia)
            ?? (elegido is not null
                ? null
                : ReglasCirugiaSegura.Falla<EncargadoVerificacionResponse>(
                    TipoFalla.Validacion, CodigosError.EncargadoInvalido, Mensajes.EncargadoInvalido));
        if (rechazo is not null)
        {
            return rechazo;
        }

        var encargado = elegido!.PersonalUuid.ToString();
        await verificaciones.AsignarEncargadoAsync(transaccion, cirugia.Id, encargado, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<EncargadoVerificacionResponse>.Exito(new EncargadoVerificacionResponse(cirugia.Folio, encargado));
    }
}
