using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarIncidencia;

/// <summary>
/// Documenta la incidencia en Expediente (ENV-002) y, si la recibe, la guarda con el folio del
/// documento. Se admite en cualquier estado de la cirugía, porque una suspensión o una falla de
/// equipo también son incidencias.
/// </summary>
public sealed class RegistrarIncidenciaHandler(
    IConexiones conexiones, IIncidenciasRepository incidencias, IEquipoQuirurgicoRepository equipo, IExpedienteCliente expediente, IHoraLocal hora)
    : IRequestHandler<RegistrarIncidenciaCommand, Resultado<IncidenciaResponse>>
{
    public async Task<Resultado<IncidenciaResponse>> Handle(RegistrarIncidenciaCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasIncidencias.Validar(command.Datos, hora.Ahora());
        if (errores.Count > 0)
        {
            return Resultado<IncidenciaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await incidencias.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<IncidenciaResponse>(command.FolioCirugia);
        }

        var autor = command.Datos.AutorUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        return integrantes.Exists(i => i.PersonalUuid == autor)
            ? await RegistrarAsync(conexion, cirugia, command, cancelacion)
            : ReglasCirugiaSegura.Falla<IncidenciaResponse>(
                TipoFalla.Validacion, CodigosError.IncidenciaInvalida, Mensajes.AutorIncidenciaFueraDelEquipo, autor, cirugia.Folio);
    }

    private async Task<Resultado<IncidenciaResponse>> RegistrarAsync(
        DbConnection conexion, CirugiaConPaciente cirugia, RegistrarIncidenciaCommand command, CancellationToken cancelacion)
    {
        var ahora = hora.Ahora();
        var numero = await incidencias.ReservarNumeroAsync(conexion, cirugia.Id, cancelacion);
        var documento = ReglasIncidencias.Documento(cirugia, command.Datos, numero, ahora);
        var respuesta = await expediente.RegistrarDocumentoAsync(documento, cancelacion);
        if (!respuesta.Respondio)
        {
            return ReglasCirugiaSegura.Falla<IncidenciaResponse>(
                TipoFalla.ServicioExterno, CodigosError.ExpedienteNoDisponible, Mensajes.ExpedienteNoRecibioIncidencia);
        }

        var incidencia = new Incidencia
        {
            Clave = Guid.CreateVersion7(),
            CirugiaId = cirugia.Id,
            Numero = numero,
            Tipo = command.Datos.Tipo!,
            Descripcion = command.Datos.Descripcion!.Trim(),
            OcurrioEn = command.Datos.FechaHora!.Value,
            AutorUuid = documento.AutorPersonalUuid,
            FolioDocumento = respuesta.Valor!,
            Responsable = command.Usuario,
            RegistradaEn = ahora,
        };
        await incidencias.InsertarAsync(conexion, incidencia, cancelacion);
        return Resultado<IncidenciaResponse>.Exito(ReglasIncidencias.ARespuesta(cirugia.Folio, incidencia));
    }
}
