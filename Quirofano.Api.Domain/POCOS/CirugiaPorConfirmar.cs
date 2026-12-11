using Quirofano.Api.Domain.Entidades;

namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía recién guardada, con su solicitud, su sala y las que se recorrieron por ella (QX-03 y QX-21.2).</summary>
public sealed record CirugiaPorConfirmar(Cirugia Cirugia, SolicitudPorProgramar Solicitud, string ClaveSala, List<RetrasoCirugia> Retrasos);
