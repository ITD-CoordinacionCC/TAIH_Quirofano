using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.config;

/// <summary>Web cuyo cliente de la API siempre falla, para probar la respuesta de la página.</summary>
public sealed class QuirofanoWebFallaFactory : QuirofanoWebFactory
{
    private ApiFallaHandler? handler;

    /// <summary>Uno solo para la Web: la prueba elige la falla antes de cada petición.</summary>
    public ApiFallaHandler Handler => handler ??= new ApiFallaHandler(base.CrearHandlerApi());

    protected override HttpMessageHandler CrearHandlerApi() => Handler;
}
