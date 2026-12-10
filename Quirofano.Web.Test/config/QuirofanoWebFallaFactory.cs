using Quirofano.Web.Test.Helpers;

namespace Quirofano.Web.Test.config;

/// <summary>Web cuyo cliente de la API siempre falla, para probar la respuesta de la página.</summary>
public sealed class QuirofanoWebFallaFactory : QuirofanoWebFactory
{
    public ApiFallaHandler Handler { get; } = new();

    protected override HttpMessageHandler CrearHandlerApi() => Handler;
}
