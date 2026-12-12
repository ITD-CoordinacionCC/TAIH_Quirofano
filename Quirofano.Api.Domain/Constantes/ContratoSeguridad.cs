namespace Quirofano.Api.Domain.Constantes;

/// <summary>Los valores del contrato de tokens de Seguridad Informática (v1.3, sección 1).</summary>
public static class ContratoSeguridad
{
    public const string Emisor = "hospital-seguridad";
    public const string Audiencia = "hospital-api";

    /// <summary>El código de Quirófano en el claim modulo.</summary>
    public const string ModuloPropio = "QX";

    public const int ToleranciaRelojSegundos = 30;
}
