using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Auth;
using CarWash.Hub.Application.Features.Dashboard;
using CarWash.Hub.Application.Features.Finance;
using CarWash.Hub.Application.Features.Machines;
using CarWash.Hub.Application.Features.Pricing;
using CarWash.Hub.Application.Features.Stations;
using CarWash.Hub.Domain.Entities;
using CarWash.Hub.Domain.Enums;
using CarWash.Hub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarWash.Hub.IntegrationTests.Dashboard;

/// <summary>
/// A station holds as many machines as are assigned to it: several are put there in one go, moved
/// between stations or sent back to the inbox, and every station-scoped view follows. A move is all
/// or nothing, and the money a machine earned stays with the station where it earned it.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class StationDevicesTests(DatabaseFixture database) : IAsyncLifetime
{
    private static readonly TimeZoneInfo Amman = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
    private static readonly AuthenticatedUser Admin = DashboardDriver.User(UserRole.SuperAdmin);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Amman).DateTime);

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(database.IsAvailable, database.SkipReason);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Several_new_machines_are_put_at_one_station_at_once()
    {
        var station = await database.CreateStationAsync();
        var elsewhere = await database.CreateStationAsync();
        var first = await MachineAsync(null);
        var second = await MachineAsync(null);
        var other = await MachineAsync(elsewhere);

        var moved = await AssignAsync(station, first.Id, second.Id);

        moved.ShouldBe(2);
        (await InboxAsync()).ShouldNotContain(machine => machine.Id == first.Id || machine.Id == second.Id);
        (await AsAdminAsync<IGasStationService, StationDto>(service => service.GetAsync(station, Token))).MachineCount.ShouldBe(2);

        var atStation = await AsAdminAsync<IFleetDashboardService, IReadOnlyList<MachineCardDto>>(service => service.GetStationMachinesAsync(station, Token));
        atStation.Select(card => card.Id).ShouldBe([first.Id, second.Id], ignoreOrder: true);
        atStation.ShouldNotContain(card => card.Id == other.Id);

        var seenByStation = await database.SharedApi.AsUserAsync<IFleetDashboardService, IReadOnlyList<MachineCardDto>>(
            DashboardDriver.User(UserRole.StationUser, station), service => service.GetMachinesAsync(Token));
        seenByStation.Select(card => card.Id).ShouldBe([first.Id, second.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task A_moved_machine_reports_to_its_new_station_and_leaves_its_revenue_behind()
    {
        var stationA = await database.CreateStationAsync();
        var stationB = await database.CreateStationAsync();
        var machine = await MachineAsync(stationA);
        await database.SharedApi.AsUserAsync<IStationPriceService, Guid>(
            Admin,
            prices => prices.SetAsync(new SetStationPriceRequest { StationId = stationA, Service = "soap", UnitPrice = 0.5m, EffectiveFrom = Today.AddDays(-6) }, Token));
        await UseAsync(machine.Code, DateTimeOffset.UtcNow.AddHours(-30));

        (await AssignAsync(stationB, machine.Id)).ShouldBe(1);

        (await CardsSeenByAsync(stationA)).ShouldNotContain(card => card.Id == machine.Id);
        (await CardsSeenByAsync(stationB)).ShouldContain(card => card.Id == machine.Id);

        var atA = await AsAdminAsync<IFinanceReportService, FinanceReportDto>(finance => finance.GetReportAsync(
            new FinanceReportQuery { From = Today.AddDays(-6), To = Today, StationIds = [stationA] }, Token));
        atA.Totals.Revenue.ShouldBe(0.5m, "the use before the move stays with the station that earned it");
    }

    [Fact]
    public async Task Taking_machines_off_their_station_sends_them_back_to_the_inbox()
    {
        var station = await database.CreateStationAsync();
        var machine = await MachineAsync(station);

        (await AssignAsync(null, machine.Id)).ShouldBe(1);

        (await InboxAsync()).ShouldContain(candidate => candidate.Id == machine.Id);
        (await AsAdminAsync<IGasStationService, StationDto>(service => service.GetAsync(station, Token))).MachineCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_machine_already_at_the_station_is_left_as_it_is()
    {
        var station = await database.CreateStationAsync();
        var already = await MachineAsync(station);
        var fresh = await MachineAsync(null);

        (await AssignAsync(station, already.Id, fresh.Id, fresh.Id)).ShouldBe(1);
        (await AsAdminAsync<IGasStationService, StationDto>(service => service.GetAsync(station, Token))).MachineCount.ShouldBe(2);
    }

    [Fact]
    public async Task An_inactive_station_is_refused()
    {
        var machine = await MachineAsync(null);
        var inactive = await AsAdminAsync<IGasStationService, StationDto>(service => service.SaveAsync(
            new SaveStationRequest { Code = $"T{Guid.NewGuid():N}"[..12].ToUpperInvariant(), Name = "Closed", NameAr = "مغلقة", IsActive = false }, Token));

        var exception = await Should.ThrowAsync<ValidationException>(() => AssignAsync(inactive.Id, machine.Id));

        exception.Errors.Keys.ShouldContain(nameof(AssignMachinesRequest.StationId));
        (await InboxAsync()).ShouldContain(candidate => candidate.Id == machine.Id);
    }

    [Fact]
    public async Task An_unknown_or_archived_machine_moves_nothing()
    {
        var station = await database.CreateStationAsync();
        var known = await MachineAsync(null);
        var archived = await MachineAsync(null);
        var settings = await AsAdminAsync<IMachineAdminService, MachineSettingsDto>(service => service.GetAsync(archived.Id, Token));
        await database.SharedApi.AsUserAsync<IMachineAdminService, bool>(Admin, async service =>
        {
            await service.DeleteAsync(new MachineArchiveRequest { Id = archived.Id, RowVersion = settings.RowVersion }, Token);
            return true;
        });

        await Should.ThrowAsync<NotFoundException>(() => AssignAsync(station, known.Id, Guid.NewGuid()));
        await Should.ThrowAsync<NotFoundException>(() => AssignAsync(station, known.Id, archived.Id));

        (await InboxAsync()).ShouldContain(candidate => candidate.Id == known.Id, "nothing moves when one machine cannot");
    }

    [Fact]
    public async Task An_empty_list_is_refused()
    {
        var station = await database.CreateStationAsync();

        var exception = await Should.ThrowAsync<ValidationException>(() => AssignAsync(station));

        exception.Errors.Keys.ShouldContain(nameof(AssignMachinesRequest.MachineIds));
    }

    [Fact]
    public async Task Only_a_Super_Admin_may_list_or_move_machines()
    {
        var station = await database.CreateStationAsync();
        var stationUser = DashboardDriver.User(UserRole.StationUser, station);
        var machine = await MachineAsync(null);

        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IMachineAdminService, IReadOnlyList<MachineSettingsDto>>(
            stationUser, service => service.ListAsync(Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IMachineAdminService, int>(
            stationUser, service => service.AssignAsync(new AssignMachinesRequest { StationId = station, MachineIds = [machine.Id] }, Token)));
        await Should.ThrowAsync<ForbiddenException>(() => database.SharedApi.AsUserAsync<IGasStationService, StationDto>(
            stationUser, service => service.GetAsync(station, Token)));
    }

    [Fact]
    public async Task An_unknown_station_is_not_found() =>
        await Should.ThrowAsync<NotFoundException>(() => AsAdminAsync<IGasStationService, StationDto>(service => service.GetAsync(Guid.NewGuid(), Token)));

    private Task<T> AsAdminAsync<TService, T>(Func<TService, Task<T>> call)
        where TService : notnull => database.SharedApi.AsUserAsync(Admin, call);

    private Task<int> AssignAsync(Guid? stationId, params Guid[] machineIds) =>
        AsAdminAsync<IMachineAdminService, int>(service => service.AssignAsync(new AssignMachinesRequest { StationId = stationId, MachineIds = machineIds }, Token));

    private Task<IReadOnlyList<MachineSettingsDto>> InboxAsync() =>
        AsAdminAsync<IMachineAdminService, IReadOnlyList<MachineSettingsDto>>(service => service.ListUnassignedAsync(Token));

    private Task<IReadOnlyList<MachineCardDto>> CardsSeenByAsync(Guid stationId) =>
        database.SharedApi.AsUserAsync<IFleetDashboardService, IReadOnlyList<MachineCardDto>>(
            DashboardDriver.User(UserRole.StationUser, stationId), service => service.GetMachinesAsync(Token));

    // A machine standing at a station (or none) before it reports, so its uses are stamped there.
    private async Task<(Guid Id, string Code)> MachineAsync(Guid? stationId)
    {
        var machine = new Machine { Id = Guid.CreateVersion7(), Code = ApiRequests.NewMachineId(), GasStationId = stationId };
        await using var context = database.CreateContext();
        context.Machines.Add(machine);
        await context.SaveChangesAsync(Token);
        return (machine.Id, machine.Code);
    }

    private async Task UseAsync(string code, DateTimeOffset at)
    {
        using var client = database.SharedApi.CreateClient();
        using var response = await client.SendAndDisposeAsync(ApiRequests.Ingest(ApiRequests.Body(code, ProcessingDriver.ServiceEvent("soap", at))));
        response.EnsureSuccessStatusCode();
        await database.SharedApi.ProcessAllPendingAsync();
    }
}
