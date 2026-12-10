namespace Quirofano.Api.Test.Helpers;

public static class ApiCliente
{
    public static Task<HttpResponseMessage> PedirTokenAsync(HttpClient cliente, string clientId, string clientSecret) =>
        cliente.PostAsync(Rutas.Token, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
        }));
}
