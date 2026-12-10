using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarConteo;

/// <summary>El conteo se hace durante la cirugía; un recuento reemplaza al anterior.</summary>
public sealed class RegistrarConteoHandler(IConexiones conexiones, ICirugiaSeguraRepository cirugiaSegura, IHoraLocal hora)
    : IRequestHandler<RegistrarConteoCommand, Resultado<ConteoResponse>>
{
    public async Task<Resultado<ConteoResponse>> Handle(RegistrarConteoCommand command, CancellationToken cancelacion)
    {
        if (!ReglasCirugiaSegura.ConteoValido(command.Datos))
        {
            return Resultado<ConteoResponse>.Fallo(
                TipoFalla.Validacion, [new ErrorResultado(CodigosError.ConteoInvalido, Mensajes.ConteoInvalido)]);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await cirugiaSegura.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null || cirugia.Estado != EstadosCirugia.EnCurso)
        {
            return cirugia is null
                ? ReglasCirugiaSegura.NoEncontrada<ConteoResponse>(command.FolioCirugia)
                : ReglasCirugiaSegura.EstadoInvalido<ConteoResponse>(cirugia);
        }

        var datos = command.Datos;
        var conteo = new ConteoQuirurgico
        {
            CirugiaId = cirugia.Id,
            GasasEntregadas = (short)datos.GasasEntregadas!.Value,
            GasasContadas = (short)datos.GasasContadas!.Value,
            InstrumentalEntregado = (short)datos.InstrumentalEntregado!.Value,
            InstrumentalContado = (short)datos.InstrumentalContado!.Value,
            InstrumentalNoUtilizado = (short)datos.InstrumentalNoUtilizado!.Value,
            Responsable = command.Responsable,
            RegistradoEn = hora.Ahora(),
        };
        await cirugiaSegura.GuardarConteoAsync(transaccion, conteo, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<ConteoResponse>.Exito(ReglasCirugiaSegura.ARespuesta(cirugia.Folio, conteo));
    }
}
