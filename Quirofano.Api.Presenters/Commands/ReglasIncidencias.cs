using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del registro de incidencias (QX-14).</summary>
public static class ReglasIncidencias
{
    /// <summary>QX-14.2: un tipo del catálogo, la descripción, cuándo ocurrió y quién la reporta.</summary>
    public static List<ErrorResultado> Validar(RegistrarIncidenciaRequest datos, DateTime ahora)
    {
        var reglas = new List<(bool Cumple, string Mensaje)>
        {
            (datos.Tipo is not null && Incidencias.Tipos.Contains(datos.Tipo), Mensajes.TipoIncidenciaInvalido),
            (DescripcionValida(datos.Descripcion), Mensajes.DescripcionIncidenciaInvalida),
            (datos.FechaHora is { Kind: DateTimeKind.Unspecified } fecha && fecha <= ahora, Mensajes.FechaIncidenciaInvalida),
            (datos.AutorUuid is not null, Mensajes.FaltaAutorIncidencia),
        };
        return reglas.Where(r => !r.Cumple).Select(r => new ErrorResultado(CodigosError.IncidenciaInvalida, r.Mensaje)).ToList();
    }

    /// <summary>El folioReferencia del documento en Expediente: QX-2026-000031-INC-001 (ENV-002).</summary>
    public static DocumentoClinico Documento(CirugiaConPaciente cirugia, RegistrarIncidenciaRequest datos, int numero, DateTime ahora) => new(
        Incidencias.TipoDocumento,
        string.Create(CultureInfo.InvariantCulture, $"{cirugia.Folio}{Incidencias.SufijoFolio}{numero:D3}"),
        cirugia.PacienteUuid,
        datos.AutorUuid!.Value,
        ahora,
        new IncidenciaContenido(datos.Tipo!, datos.Descripcion!.Trim(), datos.FechaHora!.Value));

    public static IncidenciaResponse ARespuesta(string folioCirugia, Incidencia incidencia) => new(
        incidencia.Clave,
        folioCirugia,
        incidencia.Tipo,
        incidencia.Descripcion,
        incidencia.OcurrioEn,
        incidencia.AutorUuid,
        incidencia.FolioDocumento,
        incidencia.Responsable,
        incidencia.RegistradaEn);

    private static bool DescripcionValida(string? descripcion) =>
        !string.IsNullOrWhiteSpace(descripcion) && descripcion.Trim().Length <= Incidencia.ColumnaDescripcion.Tamano;
}
