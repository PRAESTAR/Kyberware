using Kyberware.Application.Abstractions;

namespace Kyberware.Api.Endpoints;

/// <summary>
/// Administrácia používateľov (ADR-0018) — tenké HTTP adaptéry nad <see cref="IUserAdminService"/>
/// (doktrína data-flow: žiadna logika v endpointoch). Obsahuje PII → prístup riadi hostiteľ na
/// úrovni diagnostickej skupiny (<c>Program.cs</c>): za loginom keď je auth zapnutá; v Development
/// bez auth anonymne; v produkcii bez auth sa nemapuje.
/// </summary>
public static class AdminUsersEndpoints
{
    public static IEndpointRouteBuilder MapAdminUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("admin", "users");

        group.MapGet("/", async (IUserAdminService users, CancellationToken cancellationToken, int page = 1, int pageSize = 25) =>
            Results.Ok(await users.GetPageAsync(page, pageSize, cancellationToken)))
        .WithName("GetUsers")
        .WithDescription("Stránkovaný zoznam používateľov (PII — len pre administráciu).");

        group.MapPost("/{id:guid}/deactivate", async (Guid id, IUserAdminService users, CancellationToken cancellationToken) =>
            await users.SetActiveAsync(id, isActive: false, cancellationToken) ? Results.NoContent() : Results.NotFound())
        .WithName("DeactivateUser")
        .WithDescription("Deaktivuje používateľa — pri ďalšom SSO logine bude odmietnutý.");

        group.MapPost("/{id:guid}/activate", async (Guid id, IUserAdminService users, CancellationToken cancellationToken) =>
            await users.SetActiveAsync(id, isActive: true, cancellationToken) ? Results.NoContent() : Results.NotFound())
        .WithName("ActivateUser")
        .WithDescription("Znovu aktivuje deaktivovaného používateľa.");

        group.MapDelete("/{id:guid}", async (Guid id, IUserAdminService users, CancellationToken cancellationToken) =>
            await users.DeleteAsync(id, cancellationToken) ? Results.NoContent() : Results.NotFound())
        .WithName("DeleteUser")
        .WithDescription("Tvrdý výmaz používateľa (GDPR právo na vymazanie).");

        return app;
    }
}
