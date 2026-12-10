namespace Quirofano.Api.Domain.Constantes;

/// <summary>Tipos de sala (equipo.md, "Datos iniciales"). Iguales al CHECK de salas.tipo.</summary>
public static class TiposSala
{
    public const string General = "GENERAL";
    public const string TraumatologiaOrtopedia = "TRAUMATOLOGIA_ORTOPEDIA";
    public const string Ginecoobstetricia = "GINECOOBSTETRICIA";
    public const string Urgencias = "URGENCIAS";

    public static readonly List<string> Todos = [General, TraumatologiaOrtopedia, Ginecoobstetricia, Urgencias];
}
