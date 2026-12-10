using Microsoft.AspNetCore.Hosting;

namespace Quirofano.Web.Test.config;

/// <summary>Web con Sesion:CookieSoloHttps=false, como en un servidor que la sirve por HTTP.</summary>
public sealed class QuirofanoWebHttpFactory : QuirofanoWebFactory
{
    protected override void ConfigurarAjustes(IWebHostBuilder builder) =>
        builder.UseSetting("Sesion:CookieSoloHttps", "false");
}
