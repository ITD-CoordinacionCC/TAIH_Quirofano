namespace Quirofano.Api.Presenters.Resultados;

public enum TipoFalla
{
    Validacion,
    NoAutenticado,

    /// <summary>Autenticado, pero la regla del caso de uso no le permite la acción (403).</summary>
    Prohibido,
    NoEncontrado,
    Duplicado,
    Conflicto,
    ServicioExterno
}
