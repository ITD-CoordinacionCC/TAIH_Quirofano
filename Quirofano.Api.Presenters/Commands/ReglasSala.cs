using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de datos de las salas (QX-01.3 y QX-01.5), compartidas por sus casos de uso.</summary>
public static class ReglasSala
{
    public static List<ErrorResultado> ValidarRegistro(string? claveSala, string? nombre, string? tipo, string? estado)
    {
        List<ErrorResultado> errores = [];
        Agregar(errores, ClaveCabe(claveSala), CodigosError.ClaveSalaInvalida, Mensajes.ClaveSalaInvalida);
        Agregar(errores, TextoCabe(nombre, Sala.ColumnaNombre.Tamano), CodigosError.NombreSalaInvalido, Mensajes.NombreSalaInvalido);
        Agregar(errores, TiposSala.Todos.Contains(tipo ?? string.Empty), CodigosError.TipoSalaInvalido, Mensajes.TipoSalaInvalido);
        errores.AddRange(ValidarEstado(estado));
        return errores;
    }

    public static List<ErrorResultado> ValidarEstado(string? estado) =>
        EstadosSala.Todos.Contains(estado ?? string.Empty)
            ? []
            : [new ErrorResultado(CodigosError.EstadoSalaInvalido, Mensajes.EstadoSalaInvalido)];

    /// <summary>
    /// Una clave más larga que la columna no puede existir. Se revisa antes de consultar, porque
    /// el parámetro de tamaño fijo la recortaría y podría coincidir con otra sala.
    /// </summary>
    public static bool ClaveCabe(string? claveSala) => TextoCabe(claveSala, Sala.ColumnaClaveSala.Tamano);

    public static ErrorResultado SalaNoEncontrada(string claveSala) =>
        new(CodigosError.SalaNoEncontrada, string.Format(CultureInfo.InvariantCulture, Mensajes.SalaNoEncontrada, claveSala));

    public static SalaResponse ARespuesta(Sala sala) => new(sala.ClaveSala, sala.Nombre, sala.Tipo, sala.Estado);

    private static bool TextoCabe(string? texto, int tamano) =>
        !string.IsNullOrWhiteSpace(texto) && texto.Length <= tamano;

    private static void Agregar(List<ErrorResultado> errores, bool valido, string codigo, string detalle)
    {
        if (!valido)
        {
            errores.Add(new ErrorResultado(codigo, detalle));
        }
    }
}
