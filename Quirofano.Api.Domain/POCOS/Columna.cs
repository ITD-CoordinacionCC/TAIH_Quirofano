using System.Data;

namespace Quirofano.Api.Domain.POCOS;

public sealed record Columna(string Nombre, DbType Tipo, int Tamano);
