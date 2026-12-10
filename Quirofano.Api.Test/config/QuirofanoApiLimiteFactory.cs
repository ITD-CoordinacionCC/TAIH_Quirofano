namespace Quirofano.Api.Test.config;

/// <summary>Factory con un límite bajo en POST api/auth/token, para probar el 429.</summary>
public class QuirofanoApiLimiteFactory : QuirofanoApiFactory
{
    public const int Limite = 2;

    protected override int LimiteToken => Limite;
}
