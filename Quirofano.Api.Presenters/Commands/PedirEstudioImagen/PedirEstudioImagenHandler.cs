using System.Data.Common;
using System.Globalization;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirEstudioImagen;

/// <summary>
/// Manda el pedido a Imagenología (ENV-016) y, si lo recibe, lo guarda con su folio. La clave del
/// estudio es la claveOrigen: si se reenvía, Imagenología responde con el mismo folio. Las
/// indicaciones van con la sala al inicio, como se acordó.
/// </summary>
public sealed class PedirEstudioImagenHandler(
    IConexiones conexiones, IEstudiosImagenRepository estudios, IEquipoQuirurgicoRepository equipo, IImagenologiaCliente imagenologia, IHoraLocal hora)
    : IRequestHandler<PedirEstudioImagenCommand, Resultado<EstudioImagenResponse>>
{
    public async Task<Resultado<EstudioImagenResponse>> Handle(PedirEstudioImagenCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasEstudiosImagen.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<EstudioImagenResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await estudios.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<EstudioImagenResponse>(command.FolioCirugia);
        }

        var cirujano = command.Datos.CirujanoUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esCirujano = integrantes.Exists(i => i.PersonalUuid == cirujano && i.Rol == RolesEquipo.Cirujano);
        return ReglasEstudiosImagen.ValidarCirugia(cirugia, esCirujano, cirujano)
            ?? await PedirAsync(conexion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<EstudioImagenResponse>> PedirAsync(
        DbConnection conexion, CirugiaParaEstudio cirugia, PedirEstudioImagenCommand command, CancellationToken cancelacion)
    {
        var datos = command.Datos;
        var estudio = new EstudioImagen
        {
            Clave = Guid.CreateVersion7(),
            CirugiaId = cirugia.Id,
            Estudio = datos.Estudio!,
            Indicaciones = datos.Indicaciones!.Trim(),
            CirujanoUuid = datos.CirujanoUuid!.Value,
            Responsable = command.Usuario,
            SolicitadoEn = hora.Ahora(),
        };
        var indicaciones = string.Format(CultureInfo.InvariantCulture, EstudiosImagen.FormatoIndicaciones, cirugia.ClaveSala, estudio.Indicaciones);
        var folio = await imagenologia.SolicitarEstudioAsync(
            new SolicitudEstudioImagen(estudio.Clave, cirugia.Folio, cirugia.PacienteUuid, estudio.Estudio, estudio.CirujanoUuid, indicaciones),
            cancelacion);
        if (!folio.Respondio)
        {
            return ReglasCirugiaSegura.Falla<EstudioImagenResponse>(
                TipoFalla.ServicioExterno, CodigosError.ImagenologiaNoDisponible, Mensajes.ImagenologiaNoRecibio);
        }

        var registrado = new EstudioImagen
        {
            Clave = estudio.Clave,
            CirugiaId = estudio.CirugiaId,
            Estudio = estudio.Estudio,
            Indicaciones = estudio.Indicaciones,
            CirujanoUuid = estudio.CirujanoUuid,
            FolioImagenologia = folio.Valor!,
            Responsable = estudio.Responsable,
            SolicitadoEn = estudio.SolicitadoEn,
        };
        await estudios.InsertarAsync(conexion, registrado, cancelacion);
        return Resultado<EstudioImagenResponse>.Exito(ReglasEstudiosImagen.ARespuesta(cirugia.Folio, registrado));
    }
}
