namespace Quirofano.Web.Models;

public sealed record ResultadoLogin(EstadoLogin Estado, TokenModel? Token = null);
