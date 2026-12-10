namespace Quirofano.Api.Test.config;

/// <summary>Factory con un límite general bajo, para probar que cada usuario tiene el suyo.</summary>
public class QuirofanoApiLimiteGeneralFactory : QuirofanoApiFactory
{
    public const int Limite = 3;

    protected override int LimiteGeneral => Limite;
}
