using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la lista de cirugía segura (QX-07).</summary>
public static class ReglasCirugiaSegura
{
    private const string SeparadorPuntos = ", ";

    public static Resultado<T> Falla<T>(TipoFalla tipo, string codigo, string formato, params object[] datos) =>
        Resultado<T>.Fallo(tipo, [new ErrorResultado(codigo, string.Format(CultureInfo.InvariantCulture, formato, datos))]);

    public static Resultado<T> NoEncontrada<T>(string folio) =>
        Falla<T>(TipoFalla.NoEncontrado, CodigosError.CirugiaNoEncontrada, Mensajes.CirugiaNoEncontrada, folio);

    public static Resultado<T> EstadoInvalido<T>(CirugiaEnQuirofano cirugia) =>
        Falla<T>(TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado);

    public static bool FolioCabe(string folio) => folio.Length <= Cirugia.ColumnaFolio.Tamano;

    /// <summary>QX-07.1: la fase existe y trae confirmados todos sus puntos, y ninguno que no sea suyo.</summary>
    public static Resultado<FaseRegistradaResponse>? ValidarPuntos(string fase, List<string>? confirmados)
    {
        if (!CirugiaSegura.Puntos.TryGetValue(fase, out var puntos))
        {
            return Falla<FaseRegistradaResponse>(TipoFalla.Validacion, CodigosError.FaseInvalida, Mensajes.FaseInvalida);
        }

        var faltantes = puntos.Except(confirmados ?? []).ToList();
        var ajenos = (confirmados ?? []).Except(puntos).ToList();
        return faltantes.Count + ajenos.Count == 0
            ? null
            : Falla<FaseRegistradaResponse>(TipoFalla.Validacion, CodigosError.PuntosSinConfirmar, Mensajes.PuntosSinConfirmar,
                fase, string.Join(SeparadorPuntos, faltantes.Concat(ajenos)));
    }

    /// <summary>
    /// QX-07.2 a QX-07.4: la fase no está registrada, la anterior sí, y la cirugía está en el
    /// estado que la permite. Regresa null si se puede registrar.
    /// </summary>
    public static Resultado<FaseRegistradaResponse>? ValidarOrden(CirugiaEnQuirofano cirugia, string fase, List<FaseCirugiaSegura> registradas)
    {
        var indice = CirugiaSegura.Fases.IndexOf(fase);
        var anterior = indice == 0 ? null : CirugiaSegura.Fases[indice - 1];
        return (registradas.Exists(r => r.Fase == fase), anterior is null || registradas.Exists(r => r.Fase == anterior)) switch
        {
            (true, _) => Falla<FaseRegistradaResponse>(
                TipoFalla.Duplicado, CodigosError.FaseYaRegistrada, Mensajes.FaseYaRegistrada, fase, cirugia.Folio),
            (_, false) => Falla<FaseRegistradaResponse>(
                TipoFalla.Conflicto, CodigosError.FaseAnteriorPendiente, Mensajes.FaseAnteriorPendiente, fase, anterior!),
            _ when cirugia.Estado != CirugiaSegura.EstadoPermitido[fase] => EstadoInvalido<FaseRegistradaResponse>(cirugia),
            _ => null,
        };
    }

    /// <summary>QX-07.5: cantidades entre 0 y 1000, y el no utilizado no excede lo entregado.</summary>
    public static bool ConteoValido(RegistrarConteoRequest conteo)
    {
        List<int?> cantidades =
        [
            conteo.GasasEntregadas, conteo.GasasContadas, conteo.InstrumentalEntregado,
            conteo.InstrumentalContado, conteo.InstrumentalNoUtilizado,
        ];
        return cantidades.TrueForAll(cantidad => cantidad is >= 0 and <= CirugiaSegura.CantidadMaxima)
            && conteo.InstrumentalNoUtilizado <= conteo.InstrumentalEntregado;
    }

    public static ConteoResponse ARespuesta(string folio, ConteoQuirurgico conteo) => new(
        folio,
        conteo.GasasEntregadas,
        conteo.GasasContadas,
        conteo.InstrumentalEntregado,
        conteo.InstrumentalContado,
        conteo.InstrumentalNoUtilizado,
        conteo.CuentaCorrecta,
        conteo.Responsable,
        conteo.RegistradoEn);
}
