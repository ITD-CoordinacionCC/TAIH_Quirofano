using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Quirofano.Api.Test.Helpers;

/// <summary>Revisa el formato de error de CONTRATO-HOSPITAL v0.2.</summary>
public static class ErroresEsperados
{
    public static async Task AfirmarAsync(HttpResponseMessage respuesta, HttpStatusCode status, string codigo)
    {
        Assert.Equal(status, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.TryGetProperty("data", out _));
        var error = Assert.Single(json.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal(codigo, error.GetProperty("code").GetString());
        Assert.Equal(ReasonPhrases.GetReasonPhrase((int)status), error.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("detail").GetString()));
        Assert.Equal((int)status, error.GetProperty("status").GetInt32());
    }
}
