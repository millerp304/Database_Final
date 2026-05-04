using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Database_Final.Server.Features.Schedule;
using Database_Final.Server.Infrastructure;
using Database_Final.Server.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Database_Final.Server.Tests;

public sealed class ScheduleControllerTests
{
    [Fact]
    public async Task CreateEvent_ReturnsConflictPayload_WhenShiftViolatesApprovedTimeOff()
    {
        var service = new StubScheduleService
        {
            OnCreateEventAsync = (_, _, _, _) => throw new ApiException(
                StatusCodes.Status409Conflict,
                "TIMEOFF_CONFLICT",
                "This shift conflicts with approved time off.")
        };

        var controller = new ScheduleController(
            service,
            new StubCurrentUserAccessor(new CurrentUser(7, 11, "manager@example.com")));

        var request = new UpsertScheduleEventRequest
        {
            EmploymentId = 5,
            StartDateTime = new DateTimeOffset(2026, 4, 1, 14, 0, 0, TimeSpan.Zero),
            EndDateTime = new DateTimeOffset(2026, 4, 1, 22, 0, 0, TimeSpan.Zero)
        };

        var result = await controller.CreateEvent(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);

        var payloadJson = JsonSerializer.Serialize(objectResult.Value);
        Assert.Contains("\"code\":\"TIMEOFF_CONFLICT\"", payloadJson, StringComparison.Ordinal);
        Assert.Contains("\"message\":\"This shift conflicts with approved time off.\"", payloadJson, StringComparison.Ordinal);
    }

    private sealed class StubCurrentUserAccessor(CurrentUser currentUser) : ICurrentUserAccessor
    {
        public CurrentUser GetRequiredCurrentUser() => currentUser;
    }

    private sealed class StubScheduleService : IScheduleService
    {
        public Func<int, int, DateTimeOffset, DateTimeOffset, int?, CancellationToken, Task<IReadOnlyList<ScheduleEventDto>>>? OnGetEventsAsync { get; init; }

        public Func<int, int, CancellationToken, Task<IReadOnlyList<EmploymentOptionDto>>>? OnGetTeamEmploymentsAsync { get; init; }

        public Func<int, int, UpsertScheduleEventRequest, CancellationToken, Task<ScheduleEventDto>>? OnCreateEventAsync { get; init; }

        public Func<int, int, int, UpsertScheduleEventRequest, CancellationToken, Task<ScheduleEventDto>>? OnUpdateEventAsync { get; init; }

        public Func<int, int, int, CancellationToken, Task>? OnCancelEventAsync { get; init; }

        public Task<IReadOnlyList<ScheduleEventDto>> GetEventsAsync(
            int userId,
            int businessId,
            DateTimeOffset start,
            DateTimeOffset end,
            int? departmentId,
            CancellationToken cancellationToken) =>
            OnGetEventsAsync?.Invoke(userId, businessId, start, end, departmentId, cancellationToken) ??
            Task.FromResult<IReadOnlyList<ScheduleEventDto>>(Array.Empty<ScheduleEventDto>());

        public Task<IReadOnlyList<EmploymentOptionDto>> GetTeamEmploymentsAsync(int userId, int businessId, CancellationToken cancellationToken) =>
            OnGetTeamEmploymentsAsync?.Invoke(userId, businessId, cancellationToken) ??
            Task.FromResult<IReadOnlyList<EmploymentOptionDto>>(Array.Empty<EmploymentOptionDto>());

        public Task<ScheduleEventDto> CreateEventAsync(
            int userId,
            int businessId,
            UpsertScheduleEventRequest request,
            CancellationToken cancellationToken) =>
            OnCreateEventAsync?.Invoke(userId, businessId, request, cancellationToken) ??
            Task.FromResult(new ScheduleEventDto(
                1,
                request.EmploymentId,
                userId,
                "Stub User",
                "General",
                "Team Member",
                request.StartDateTime,
                request.EndDateTime,
                request.Type,
                request.Status,
                request.Source,
                request.Notes));

        public Task<ScheduleEventDto> UpdateEventAsync(
            int userId,
            int businessId,
            int id,
            UpsertScheduleEventRequest request,
            CancellationToken cancellationToken) =>
            OnUpdateEventAsync?.Invoke(userId, businessId, id, request, cancellationToken) ??
            Task.FromResult(new ScheduleEventDto(
                id,
                request.EmploymentId,
                userId,
                "Stub User",
                "General",
                "Team Member",
                request.StartDateTime,
                request.EndDateTime,
                request.Type,
                request.Status,
                request.Source,
                request.Notes));

        public Task CancelEventAsync(int userId, int businessId, int id, CancellationToken cancellationToken) =>
            OnCancelEventAsync?.Invoke(userId, businessId, id, cancellationToken) ?? Task.CompletedTask;
    }
}
