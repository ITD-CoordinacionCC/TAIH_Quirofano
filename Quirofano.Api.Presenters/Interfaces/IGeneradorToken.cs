using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IGeneradorToken
{
    TokenResponse Generar(Cuenta cuenta);
}
