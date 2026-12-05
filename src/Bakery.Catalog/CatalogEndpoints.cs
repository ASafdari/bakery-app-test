using Bakery.SharedKernel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Bakery.Catalog;

/// <summary>HTTP endpoints of the Catalog module: the public menu and the owner's bread admin (AC-020, AC-023).</summary>
public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalog(this IEndpointRouteBuilder endpoints)
    {
        // Anonymous on purpose: the customer order page shows the menu without signing in (AC-001).
        endpoints.MapGet("/api/products", ListMenu).AllowAnonymous().WithName("ListProducts");

        var admin = endpoints.MapGroup("/api/admin/products").RequireAuthorization(Permissions.AdminCatalog);
        admin.MapGet("", List).WithName("AdminListProducts");
        admin.MapGet("/{id:guid}", Get)
            .WithName("AdminGetProduct").Produces<ProductDto>().ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPost("", Create)
            .WithName("AdminCreateProduct").Produces<ProductDto>(StatusCodes.Status201Created).ProducesValidationProblem();
        admin.MapPut("/{id:guid}", Update)
            .WithName("AdminUpdateProduct").Produces<ProductDto>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<Ok<IReadOnlyList<ProductDto>>> ListMenu(CatalogService catalog, CancellationToken ct) =>
        TypedResults.Ok(await catalog.ListAsync(onSaleOnly: true, ct));

    private static async Task<Ok<IReadOnlyList<ProductDto>>> List(CatalogService catalog, CancellationToken ct) =>
        TypedResults.Ok(await catalog.ListAsync(onSaleOnly: false, ct));

    private static async Task<IResult> Get(Guid id, CatalogService catalog, CancellationToken ct) =>
        (await catalog.GetAsync(id, ct)).ToHttp(TypedResults.Ok);

    private static async Task<IResult> Create(ProductInput input, CatalogService catalog, CancellationToken ct) =>
        (await catalog.CreateAsync(input, ct)).ToHttp(p => TypedResults.Created($"/api/admin/products/{p.Id}", p));

    private static async Task<IResult> Update(Guid id, ProductInput input, CatalogService catalog, CancellationToken ct) =>
        (await catalog.UpdateAsync(id, input, ct)).ToHttp(TypedResults.Ok);
}
