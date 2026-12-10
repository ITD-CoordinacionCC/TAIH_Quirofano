namespace Quirofano.Api.Domain.Constantes;

/// <summary>Registro anestésico (QX-08) y nota anestésica para Expediente (ENV-002).</summary>
public static class Anestesia
{
    /// <summary>Tipos de anestesia (QX-08.2); también se informan a Piso al entregar (QX-13).</summary>
    public static readonly List<string> Tipos = ["GENERAL", "REGIONAL", "LOCAL", "SEDACION"];

    public const int AsaMinima = 1;
    public const int AsaMaxima = 6;

    /// <summary>Estados en los que el anestesiólogo registra: desde la preparación hasta que termina.</summary>
    public static readonly List<string> EstadosQuePermitenRegistrar =
        [EstadosCirugia.EnPreparacion, EstadosCirugia.EnCurso, EstadosCirugia.Terminada];

    public const string TipoDocumento = "NOTA_ANESTESICA";

    /// <summary>folioReferencia de la nota en Expediente: el folio de la cirugía con este sufijo (ENV-002).</summary>
    public const string SufijoFolio = "-ANESTESICA";
}
