using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Oficina.Domain;

namespace Oficina.Api.Errors;

public class ExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            DomainException e => (StatusCodes.Status400BadRequest, e.Message),
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
                => (StatusCodes.Status413PayloadTooLarge, "A requisição é grande demais."),
            BadHttpRequestException bad => (bad.StatusCode, "Requisição inválida."),
            DbUpdateConcurrencyException
                => (StatusCodes.Status409Conflict, "Outra pessoa alterou este registro agora. Tente de novo."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } pg
                => (StatusCodes.Status409Conflict, DuplicateMessage(pg)),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } }
                => (StatusCodes.Status409Conflict, "Este registro possui vínculos e não pode ser apagado."),
            PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire }
                or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire } }
                => (StatusCodes.Status400BadRequest, "O texto enviado tem caracteres inválidos."),
            _ => (0, string.Empty)
        };

        if (status == 0)
            return false;

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title }
        });
    }

    private static string DuplicateMessage(DbUpdateException exception) =>
        (exception.InnerException as PostgresException)?.ConstraintName switch
        {
            "ix_customers_cpf" => "Já existe um cliente com este CPF.",
            "ix_vehicles_plate" => "Já existe um veículo com esta placa.",
            "ix_parts_sku" => "Já existe uma peça com este código.",
            _ => "Registro duplicado."
        };
}
