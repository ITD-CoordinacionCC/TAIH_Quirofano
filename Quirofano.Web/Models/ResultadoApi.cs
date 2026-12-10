namespace Quirofano.Web.Models;

/// <summary>Resultado de una llamada a la API: el valor, o los mensajes de error para mostrar.</summary>
public sealed record ResultadoApi<T>(T? Valor, List<string> Errores)
{
    public bool EsExitoso => Errores.Count == 0;

    public static ResultadoApi<T> Exito(T valor) => new(valor, []);

    public static ResultadoApi<T> Fallo(List<string> errores) => new(default, errores);
}
