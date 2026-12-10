using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarEncargado;

/// <summary>Un nuevo encargado reemplaza al anterior mientras la cirugía siga programada.</summary>
public sealed class AsignarEncargadoHandler(IConexiones conexiones, IVerificacionRepository verificaciones, ICuentasRepository cuentas)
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

        var usuario = command.Usuario?.Trim() ?? string.Empty;
        var cuenta = usuario.Length > 0 && usuario.Length <= Cuenta.ColumnaClientId.Tamano
            ? await cuentas.ObtenerActivaAsync(conexion, transaccion, usuario, cancelacion)
            : null;
        var rechazo = ReglasVerificacion.ValidarEstado<EncargadoVerificacionResponse>(cirugia)
            ?? (cuenta is not null && Verificacion.RolesEncargado.Contains(cuenta.Rol)
                ? null
                : ReglasCirugiaSegura.Falla<EncargadoVerificacionResponse>(
                    TipoFalla.Validacion, CodigosError.EncargadoInvalido, Mensajes.EncargadoInvalido, usuario));
        if (rechazo is not null)
        {
            return rechazo;
        }

        await verificaciones.AsignarEncargadoAsync(transaccion, cirugia.Id, cuenta!.ClientId, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<EncargadoVerificacionResponse>.Exito(new EncargadoVerificacionResponse(cirugia.Folio, cuenta.ClientId));
    }
}
