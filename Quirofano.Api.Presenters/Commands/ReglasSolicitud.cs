using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la solicitud de cirugía (QX-02.3, QX-02.4 y REC-005).</summary>
public static class ReglasSolicitud
{
    private const int SangreEstabilizacionMaxima = 20;

    public static List<ErrorResultado> Validar(RecibirSolicitudRequest datos, string? moduloCuenta)
    {
        List<ErrorResultado> errores = [];
        Agregar(errores, ModuloValido(datos.ModuloOrigen, moduloCuenta), CodigosError.ModuloOrigenInvalido, Mensajes.ModuloOrigenInvalido);
        Agregar(errores, TextoCabe(datos.FolioReferencia, SolicitudCirugia.ColumnaFolioReferencia.Tamano), CodigosError.FolioReferenciaInvalido, Mensajes.FolioReferenciaInvalido);
        Agregar(errores, datos.PacienteUuid.HasValue, CodigosError.PacienteRequerido, Mensajes.PacienteRequerido);
        Agregar(errores, TextoCabe(datos.ClaveProcedimiento, Procedimiento.ColumnaClaveProcedimiento.Tamano), CodigosError.ProcedimientoInvalido, Mensajes.ProcedimientoInvalido);
        Agregar(errores, TextoCabe(datos.Diagnostico, SolicitudCirugia.ColumnaDiagnostico.Tamano), CodigosError.DiagnosticoInvalido, Mensajes.DiagnosticoInvalido);
        Agregar(errores, TextoCabe(datos.Cie10, SolicitudCirugia.ColumnaCie10.Tamano), CodigosError.Cie10Invalido, Mensajes.Cie10Invalido);
        Agregar(errores, Solicitudes.TiposCirugia.Contains(datos.TipoCirugia ?? string.Empty), CodigosError.TipoCirugiaInvalido, Mensajes.TipoCirugiaInvalido);
        Agregar(errores, datos.EdadPaciente is null or (>= 0 and <= Solicitudes.EdadMaxima), CodigosError.EdadPacienteInvalida, Mensajes.EdadPacienteInvalida);
        errores.AddRange(ValidarSangre(datos));
        return errores;
    }

    /// <summary>Convierte los nombres de REC-001 al catálogo de Banco de Sangre (REC-005).</summary>
    public static string? Componente(string? componente) =>
        componente is not null && Solicitudes.ComponentesAnteriores.TryGetValue(componente, out var actual) ? actual : componente;

    public static List<AvisoSolicitudResponse> Avisos(List<SolicitudCirugia> empalmes) =>
        empalmes.ConvertAll(otra => new AvisoSolicitudResponse(
            otra.Folio, otra.Estado, string.Format(CultureInfo.InvariantCulture, Mensajes.Empalme, otra.Folio, otra.Estado)));

    public static SolicitudResponse ARespuesta(SolicitudCirugia solicitud) =>
        ARespuesta(solicitud, ArbolPrioridad.Calcular(new DatosPrioridad(solicitud.TipoCirugia, solicitud.EdadPaciente, solicitud.PacienteEmbarazada)));

    private static SolicitudResponse ARespuesta(SolicitudCirugia solicitud, Prioridad prioridad) => new(
        solicitud.Folio,
        solicitud.ModuloOrigen,
        solicitud.FolioReferencia,
        solicitud.PacienteUuid,
        solicitud.ClaveProcedimiento,
        solicitud.Procedimiento,
        solicitud.Diagnostico,
        solicitud.TipoCirugia,
        solicitud.RequiereSangre,
        solicitud.ComponenteSangre,
        solicitud.UnidadesSangre,
        solicitud.Estado,
        solicitud.MotivoRechazo,
        solicitud.FechaSolicitud,
        solicitud.DuracionMinutos,
        solicitud.SangreEstabilizacion.ConvertAll(sangre => new SangreEstabilizacionResponse(
            sangre.FolioBancoSangre, sangre.Componente, sangre.Solicitadas, sangre.Entregadas, sangre.Pendientes)),
        prioridad.Nivel,
        prioridad.Criterio);

    public static bool TextoCabe(string? texto, int tamano) => !string.IsNullOrWhiteSpace(texto) && texto.Length <= tamano;

    /// <summary>QX-02.4: con sangre van un componente del catálogo y las unidades.</summary>
    private static List<ErrorResultado> ValidarSangre(RecibirSolicitudRequest datos)
    {
        var requiere = datos.RequiereSangre == true;
        List<ErrorResultado> errores = [];
        Agregar(errores, datos.RequiereSangre.HasValue, CodigosError.RequiereSangreRequerido, Mensajes.RequiereSangreRequerido);
        Agregar(errores, !requiere || ComponenteValido(Componente(datos.ComponenteSangre)), CodigosError.ComponenteSangreInvalido, Mensajes.ComponenteSangreInvalido);
        Agregar(errores, !requiere || datos.UnidadesSangre.HasValue, CodigosError.UnidadesSangreRequeridas, Mensajes.UnidadesSangreRequeridas);
        Agregar(errores, !requiere || datos.UnidadesSangre is null or (>= 1 and <= Solicitudes.UnidadesMaximas), CodigosError.UnidadesSangreInvalidas, Mensajes.UnidadesSangreInvalidas);
        var estabilizacion = datos.SangreEstabilizacion ?? [];
        Agregar(errores, estabilizacion.Count <= SangreEstabilizacionMaxima && estabilizacion.TrueForAll(EstabilizacionValida), CodigosError.SangreEstabilizacionInvalida, Mensajes.SangreEstabilizacionInvalida);
        return errores;
    }

    private static bool EstabilizacionValida(SangreEstabilizacionRequest sangre) =>
        TextoCabe(sangre.FolioBancoSangre, SangreEstabilizacion.ColumnaFolioBancoSangre.Tamano)
        && ComponenteValido(Componente(sangre.Componente))
        && sangre is { Solicitadas: >= 1 and <= Solicitudes.UnidadesMaximas, Entregadas: >= 0, Pendientes: >= 0 };

    private static bool ComponenteValido(string? componente) => Solicitudes.ComponentesSangre.Contains(componente ?? string.Empty);

    /// <summary>El módulo de origen es el de la cuenta que manda la solicitud; Piso puede usar PH o HOS.</summary>
    private static bool ModuloValido(string? moduloOrigen, string? moduloCuenta) =>
        Solicitudes.ModulosOrigen.Contains(moduloOrigen ?? string.Empty)
        && (moduloOrigen == moduloCuenta || (EsPiso(moduloOrigen) && EsPiso(moduloCuenta)));

    private static bool EsPiso(string? modulo) => Solicitudes.CodigosPiso.Contains(modulo ?? string.Empty);

    private static void Agregar(List<ErrorResultado> errores, bool valido, string codigo, string detalle)
    {
        if (!valido)
        {
            errores.Add(new ErrorResultado(codigo, detalle));
        }
    }
}
