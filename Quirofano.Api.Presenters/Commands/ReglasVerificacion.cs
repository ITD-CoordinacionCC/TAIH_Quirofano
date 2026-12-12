using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la verificación preoperatoria (QX-06).</summary>
public static class ReglasVerificacion
{
    private const string Separador = ", ";

    /// <summary>QX-06.8: solo se verifica y se asigna encargado a una cirugía programada.</summary>
    public static Resultado<T>? ValidarEstado<T>(CirugiaParaVerificar cirugia) =>
        cirugia.Estado == EstadosCirugia.Programada
            ? null
            : ReglasCirugiaSegura.Falla<T>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado);

    /// <summary>Los integrantes del equipo que pueden ser el encargado (QX-06.1), una vez cada uno.</summary>
    public static List<CandidatoEncargadoResponse> Candidatos(List<EquipoQuirurgico> equipo) => equipo
        .Where(integrante => Verificacion.RolesEncargado.Contains(integrante.Rol))
        .DistinctBy(integrante => integrante.PersonalUuid)
        .Select(integrante => new CandidatoEncargadoResponse(integrante.PersonalUuid, integrante.NombreCompleto, integrante.Rol))
        .ToList();

    /// <summary>Para registrar: la cirugía programada (QX-06.8) y quien registra, su encargado.</summary>
    public static Resultado<VerificacionResultadoResponse>? ValidarCirugia(CirugiaParaVerificar cirugia, string usuario) =>
        ValidarEstado<VerificacionResultadoResponse>(cirugia) ?? ValidarEncargado(cirugia, usuario);

    /// <summary>Solo el encargado asignado registra la verificación.</summary>
    private static Resultado<VerificacionResultadoResponse>? ValidarEncargado(CirugiaParaVerificar cirugia, string usuario) =>
        cirugia.Encargado switch
        {
            null => ReglasCirugiaSegura.Falla<VerificacionResultadoResponse>(
                TipoFalla.Conflicto, CodigosError.EncargadoNoAsignado, Mensajes.EncargadoNoAsignado, cirugia.Folio),
            _ when !string.Equals(cirugia.Encargado, usuario, StringComparison.OrdinalIgnoreCase) => ReglasCirugiaSegura.Falla<VerificacionResultadoResponse>(
                TipoFalla.Prohibido, CodigosError.NoEsEncargado, Mensajes.NoEsEncargado, cirugia.Folio),
            _ => null,
        };

    /// <summary>
    /// QX-06.9: cada punto se contesta una sola vez, con true o false, y no hay puntos que no
    /// existan. Regresa null si están todos.
    /// </summary>
    public static Resultado<VerificacionResultadoResponse>? ValidarRespuestas(List<RespuestaPuntoRequest>? respuestas)
    {
        var contestadas = (respuestas ?? []).Where(r => r.Cumplido is not null).Select(r => r.Punto ?? string.Empty).ToList();
        var revisar = Verificacion.Puntos.Where(punto => contestadas.Count(c => c == punto) != 1)
            .Concat((respuestas ?? []).Select(r => r.Punto ?? string.Empty).Where(punto => !Verificacion.Puntos.Contains(punto)))
            .Distinct()
            .ToList();
        return revisar.Count == 0
            ? null
            : ReglasCirugiaSegura.Falla<VerificacionResultadoResponse>(
                TipoFalla.Validacion, CodigosError.PuntosSinContestar, Mensajes.PuntosSinContestar, string.Join(Separador, revisar));
    }

    /// <summary>
    /// QX-06.5 a QX-06.7: un punto no cumplido, o un paciente que Trabajo Social o Expediente no
    /// conocen, hace la verificación no apta. Si no hay fallas conocidas pero algún módulo no
    /// respondió, queda no verificada; nunca se da por verificada. La sangre no se exige (QX-06.4).
    /// </summary>
    public static (string Resultado, string? Motivo) Calcular(Antecedentes antecedentes, List<RespuestaPuntoRequest> respuestas)
    {
        var fallidos = respuestas.Where(r => r.Cumplido == false).Select(r => r.Punto!).ToList();
        if (antecedentes.Identidad.Estado == Verificacion.NoEncontrado)
        {
            fallidos.Insert(0, Verificacion.IdentidadConfirmada);
        }

        if (antecedentes.ResumenClinico.Estado == Verificacion.NoEncontrado)
        {
            fallidos.Insert(0, Verificacion.ResumenClinicoDisponible);
        }

        var sinRespuesta = SinRespuesta(antecedentes);
        return (fallidos.Count, sinRespuesta.Count) switch
        {
            ( > 0, _) => (Verificacion.NoApta, Formato(Mensajes.MotivoNoApta, fallidos)),
            (_, > 0) => (Verificacion.NoVerificado, Formato(Mensajes.MotivoNoVerificado, sinRespuesta)),
            _ => (Verificacion.Apta, null),
        };
    }

    /// <summary>Apta pasa a en preparación, no apta se suspende y no verificada sigue programada.</summary>
    public static string EstadoResultante(string resultado) => resultado switch
    {
        Verificacion.Apta => EstadosCirugia.EnPreparacion,
        Verificacion.NoApta => EstadosCirugia.Suspendida,
        _ => EstadosCirugia.Programada,
    };

    public static VerificacionRegistradaResponse ARespuesta(
        string folio, string estadoCirugia, VerificacionPreoperatoria verificacion, List<PuntoVerificacion> puntos) => new(
        folio,
        verificacion.Resultado,
        verificacion.Motivo,
        estadoCirugia,
        verificacion.Identidad,
        verificacion.ResumenClinico,
        verificacion.Sangre,
        verificacion.SangreDisponible,
        puntos.ConvertAll(punto => new PuntoVerificacionResponse(punto.Punto, punto.Cumplido)),
        verificacion.Responsable,
        verificacion.RegistradaEn);

    private static List<string> SinRespuesta(Antecedentes antecedentes)
    {
        var modulos = new Dictionary<string, string>
        {
            [Verificacion.TrabajoSocial] = antecedentes.Identidad.Estado,
            [Verificacion.Expediente] = antecedentes.ResumenClinico.Estado,
            [Verificacion.BancoSangre] = antecedentes.Sangre.Estado,
        };
        return modulos.Where(modulo => modulo.Value == Verificacion.NoVerificado).Select(modulo => modulo.Key).ToList();
    }

    private static string Formato(string formato, List<string> elementos) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, formato, string.Join(Separador, elementos));
}
