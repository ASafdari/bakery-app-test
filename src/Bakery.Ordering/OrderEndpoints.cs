using Bakery.SharedKernel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Bakery.Ordering;

/// <summary>HTTP endpoints of the Ordering module for customers: placing an order and its confirmation page.</summary>
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Anonymous on purpose: customers order as guests (spec, Goals). Rate limited per customer address (design Q2).
        endpoints.MapPost("/api/orders", Place).AllowAnonymous().RequireRateLimiting(RateLimits.PublicWrites).WithName("PlaceOrder")
            .Produces<PlacedOrderDto>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict).ProducesProblem(StatusCodes.Status429TooManyRequests);
        // Anonymous on purpose: the confirmation link is the customer's only key; the token is checked against its hash.
        endpoints.MapGet("/api/orders/{id:guid}/confirmation", Confirmation).AllowAnonymous().WithName("GetOrderConfirmation")
            .Produces<ConfirmationDto>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> Place(PlaceOrderRequest request, PlaceOrderHandler handler, CancellationToken ct) =>
        (await handler.HandleAsync(request, ct)).ToHttp(placed => TypedResults.Created((string?)null, placed));

    private static async Task<IResult> Confirmation(Guid id, string? t, OrderConfirmations confirmations, CancellationToken ct) =>
        (await confirmations.GetAsync(id, t, ct)).ToHttp(TypedResults.Ok);
}
