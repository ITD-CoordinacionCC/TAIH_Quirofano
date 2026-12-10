namespace Quirofano.Api.Domain.Constantes;

/// <summary>Nota postoperatoria (QX-09) para Expediente (ENV-002).</summary>
public static class NotaPostoperatoria
{
    public const string TipoDocumento = "NOTA_POSTOPERATORIA";

    /// <summary>folioReferencia de la nota en Expediente: el folio de la cirugía con este sufijo (ENV-002).</summary>
    public const string SufijoFolio = "-POSTOP";

    public const int SangradoMaximoMl = 20000;

    /// <summary>El diagnóstico de la solicitud va con el formato de Expediente (ENV-002).</summary>
    public const string TipoDiagnostico = "PRINCIPAL";
    public const string CertezaDiagnostico = "PRESUNTIVO";
}
