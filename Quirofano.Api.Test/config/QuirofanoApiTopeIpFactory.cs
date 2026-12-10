namespace Quirofano.Api.Test.config;

/// <summary>Factory con un tope bajo de POST api/auth/token por IP, para probar su 429.</summary>
public class QuirofanoApiTopeIpFactory : QuirofanoApiFactory
{
    public const int Limite = 3;

    protected override int LimiteTokenPorIp => Limite;
}
