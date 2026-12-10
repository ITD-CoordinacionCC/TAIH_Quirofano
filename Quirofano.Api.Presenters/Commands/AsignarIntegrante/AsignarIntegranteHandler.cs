using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.AsignarIntegrante;

/// <summary>
/// Con la cirugía y la persona bloqueadas: revisa el estado, el duplicado y el empalme; valida a
/// la persona con Trabajo Social y la agrega al equipo. Si Trabajo Social no responde, no se guarda nada.
/// </summary>
public sealed class AsignarIntegranteHandler(
    IConexiones conexiones,
    ICirugiaSeguraRepository cirugias,
    IEquipoQuirurgicoRepository equipo,
    ITrabajoSocialCliente trabajoSocial)
    : IRequestHandler<AsignarIntegranteCommand, Resultado<IntegranteEquipoResponse>>
{
    public async Task<Resultado<IntegranteEquipoResponse>> Handle(AsignarIntegranteCommand command, CancellationToken cancelacion)
    {
        var invalida = ReglasEquipo.Validar(command.Datos);
        if (invalida is not null)
        {
            return invalida;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await cirugias.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        return cirugia is null
            ? ReglasCirugiaSegura.NoEncontrada<IntegranteEquipoResponse>(command.FolioCirugia)
            : ReglasEquipo.ValidarEstado(cirugia)
                ?? await AsignarAsync(transaccion, cirugia, command.Datos.PersonalUuid!.Value, command.Datos.Rol!, cancelacion);
    }

    private async Task<Resultado<IntegranteEquipoResponse>> AsignarAsync(
        DbTransaction transaccion, CirugiaEnQuirofano cirugia, Guid personalUuid, string rol, CancellationToken cancelacion)
    {
        var actual = await equipo.ConsultarAsync(transaccion.Connection!, transaccion, cirugia.Id, cancelacion);
        var duplicado = ReglasEquipo.ValidarDuplicado(cirugia, actual, personalUuid, rol);
        if (duplicado is not null)
        {
            return duplicado;
        }

        await equipo.BloquearPersonaAsync(transaccion, personalUuid, cancelacion);
        var empalme = await equipo.BuscarEmpalmeAsync(transaccion, cirugia.Id, personalUuid, cancelacion);
        if (empalme is not null)
        {
            return ReglasEquipo.NoDisponible(personalUuid, empalme);
        }

        var persona = await trabajoSocial.ConsultarPersonalAsync(personalUuid, cancelacion);
        return ReglasEquipo.ValidarPersona(personalUuid, persona)
            ?? await GuardarAsync(transaccion, cirugia, persona.Valor!, rol, cancelacion);
    }

    private async Task<Resultado<IntegranteEquipoResponse>> GuardarAsync(
        DbTransaction transaccion, CirugiaEnQuirofano cirugia, PersonaPersonal persona, string rol, CancellationToken cancelacion)
    {
        var integrante = new EquipoQuirurgico
        {
            CirugiaId = cirugia.Id,
            PersonalUuid = persona.PersonalUuid,
            Rol = rol,
            NombreCompleto = ReglasEquipo.Nombre(persona),
        };
        await equipo.InsertarAsync(transaccion, integrante, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<IntegranteEquipoResponse>.Exito(ReglasEquipo.ARespuesta(cirugia.Folio, integrante));
    }
}
