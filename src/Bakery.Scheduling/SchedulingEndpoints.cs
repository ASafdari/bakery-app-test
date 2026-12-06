using Bakery.SharedKernel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Bakery.Scheduling;

/// <summary>HTTP endpoints of the Scheduling module: customer slots and the owner's hours and closed dates.</summary>
public static class SchedulingEndpoints
{
    public static IEndpointRouteBuilder MapScheduling(this IEndpointRouteBuilder endpoints)
    {
        // Anonymous on purpose: customers pick a slot on the order page without signing in (AC-002).
        endpoints.MapGet("/api/slots", GetSlots).AllowAnonymous().WithName("ListSlots")
            .Produces<SlotDto[]>().ProducesProblem(StatusCodes.Status400BadRequest);
        // Anonymous on purpose: the order page shows today's hours and the cancel cutoff to every visitor.
        endpoints.MapGet("/api/schedule/public", GetPublicSchedule).AllowAnonymous().WithName("GetPublicSchedule");

        var schedule = endpoints.MapGroup("/api/admin/schedule").RequireAuthorization(Permissions.AdminSchedule);
        schedule.MapGet("", GetSchedule).WithName("AdminGetSchedule");
        schedule.MapPut("", SaveSchedule).WithName("AdminSaveSchedule").Produces<ScheduleDto>().ProducesValidationProblem();

        var closed = endpoints.MapGroup("/api/admin/closed-dates").RequireAuthorization(Permissions.AdminSchedule);
        closed.MapGet("", ListClosedDates).WithName("AdminListClosedDates");
        closed.MapPost("", CloseDate).WithName("AdminCloseDate").Produces<ClosedDateDto>().ProducesValidationProblem();
        closed.MapDelete("/{date}", ReopenDate).WithName("AdminReopenDate");
        return endpoints;
    }

    /// <summary>Slots for one date with the places left: capacity minus the orders Ordering counted (AC-002, AC-022).</summary>
    private static async Task<IResult> GetSlots(DateOnly date, ScheduleService schedule, IBookedSlots booked, CancellationToken ct)
    {
        if (!BookingWindow.IsInWindow(date, await schedule.TodayAsync(ct)))
        {
            return Result<SlotDto[]>.Fail(new Error("scheduling.out_of_window",
                $"Choose a date from today to {BookingWindow.DaysAhead} days ahead.", ErrorKind.Validation)).ToHttp(TypedResults.Ok);
        }

        var plan = await schedule.GetSlotPlanAsync(date, ct);
        var taken = await booked.BookedAsync(date, ct);
        return TypedResults.Ok(plan.Starts.Select(start =>
        {
            // A lowered capacity can leave a slot over it (AC-022): it shows 0 left, never a negative number.
            var remaining = Math.Max(0, plan.Capacity - taken.GetValueOrDefault(start));
            var state = plan switch
            {
                { Closed: true } => SlotState.Closed,
                { TooLate: true } => SlotState.TooLate,
                _ when remaining == 0 => SlotState.Full,
                _ => SlotState.Open,
            };
            return new SlotDto(start, remaining, state);
        }).ToArray());
    }

    private static async Task<Ok<PublicScheduleDto>> GetPublicSchedule(ScheduleService schedule, CancellationToken ct) =>
        TypedResults.Ok(await schedule.GetPublicAsync(ct));

    private static async Task<Ok<ScheduleDto>> GetSchedule(ScheduleService schedule, CancellationToken ct) =>
        TypedResults.Ok(await schedule.GetAsync(ct));

    private static async Task<IResult> SaveSchedule(ScheduleInput input, ScheduleService schedule, CancellationToken ct) =>
        (await schedule.SaveAsync(input, ct)).ToHttp(TypedResults.Ok);

    private static async Task<Ok<IReadOnlyList<ClosedDateDto>>> ListClosedDates(ScheduleService schedule, CancellationToken ct) =>
        TypedResults.Ok(await schedule.ListClosedDatesAsync(ct));

    private static async Task<IResult> CloseDate(ClosedDateInput input, ScheduleService schedule, CancellationToken ct) =>
        (await schedule.CloseDateAsync(input.Date, input.Note, ct)).ToHttp(TypedResults.Ok);

    private static async Task<NoContent> ReopenDate(DateOnly date, ScheduleService schedule, CancellationToken ct)
    {
        await schedule.ReopenDateAsync(date, ct);
        return TypedResults.NoContent();
    }
}
