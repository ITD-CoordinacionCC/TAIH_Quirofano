namespace Quirofano.Api.Domain.Constantes;

/// <summary>Pedidos de reposición a Almacén (QX-18, ENV-011).</summary>
public static class Requisiciones
{
    public const int ClaveArticuloMaxima = 30;
    public const int UnidadMaxima = 15;
    public const int CantidadMaxima = 9999;
    public const int ArticulosMaximos = 50;

    /// <summary>Cuántos pedidos muestra la consulta, de los más recientes.</summary>
    public const int Recientes = 50;
}
