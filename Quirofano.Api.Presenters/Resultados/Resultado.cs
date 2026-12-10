namespace Quirofano.Api.Presenters.Resultados;

public sealed class Resultado<T>
{
    private Resultado(T? valor, TipoFalla? falla, List<ErrorResultado> errores)
    {
        Valor = valor;
        Falla = falla;
        Errores = errores;
    }

    public T? Valor { get; }

    public TipoFalla? Falla { get; }

    public List<ErrorResultado> Errores { get; }

    public bool EsExitoso => Falla is null;

    public static Resultado<T> Exito(T valor) => new(valor, null, []);

    public static Resultado<T> Fallo(TipoFalla falla, List<ErrorResultado> errores) => new(default, falla, errores);
}
