using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.config;

/// <summary>
/// API con una base propia donde se controla qué salas están libres (QX-21.2): aquí no registran
/// salas las demás pruebas.
/// </summary>
public class QuirofanoApiSinSalasFactory : QuirofanoApiFactory
{
    protected override string NombreBaseDatos => SalasOcupadasPrueba.BaseDatos;

    protected override string DatosSql => CuentasPrueba.Sql + PrioridadPrueba.Sql + SalasOcupadasPrueba.Sql;
}
