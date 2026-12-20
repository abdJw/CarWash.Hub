using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Application.Features.Auth;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Domain.Entities.Site;
using CarWash.Hub.Domain.Enums;
using CarWash.Hub.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarWash.Hub.IntegrationTests.Site;

/// <summary>
/// Contact requests: what the public form stores, the daily caps that survive a recycle, spam, and
/// the admin side - reading marks it read, status and note, deleting for good, e-mail bookkeeping.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ContactRequestServiceTests(DatabaseFixture database) : IAsyncLifetime
{
    private static readonly AuthenticatedUser Admin = DashboardDriver.User(UserRole.SuperAdmin);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(database.IsAvailable, database.SkipReason);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_message_is_stored_cleaned_with_its_phone_normalised()
    {
        var phone = UniquePhone();
        (await SubmitAsync(phone, name: "  زائر\u202E\u202E تجريبي  ", message: "سطر أول\r\nسطر ثانٍ")).ShouldBe(ContactSubmitOutcome.Accepted);

        await using var context = database.CreateContext();
        var stored = await context.Set<ContactRequest>().OrderByDescending(r => r.Id).FirstAsync(r => r.Phone == phone, Token);
        stored.Name.ShouldBe("زائر تجريبي", "bidi overrides and outer spaces are removed");
        stored.Message.ShouldBe("سطر أول\nسطر ثانٍ");
        stored.PhoneDigits.ShouldBe("962" + phone[1..]);
        stored.Status.ShouldBe(ContactRequestStatus.New);
        stored.Language.ShouldBe("ar");
    }

    [Fact]
    public async Task One_phone_number_is_capped_per_day_even_written_differently()
    {
        var phone = UniquePhone();
        var international = "+962 " + phone[1..];
        (await SubmitAsync(phone)).ShouldBe(ContactSubmitOutcome.Accepted);
        (await SubmitAsync(international)).ShouldBe(ContactSubmitOutcome.Accepted);
        (await SubmitAsync("00962" + phone[1..])).ShouldBe(ContactSubmitOutcome.Accepted);
        (await SubmitAsync(phone)).ShouldBe(ContactSubmitOutcome.LimitReached);
    }

    [Fact]
    public async Task A_message_full_of_links_is_filed_as_spam_and_never_emailed()
    {
        var phone = UniquePhone();
        await SubmitAsync(phone, message: "buy http://a.example http://b.example www.c.example now");

        await using var context = database.CreateContext();
        var stored = await context.Set<ContactRequest>().OrderByDescending(r => r.Id).FirstAsync(r => r.Phone == phone, Token);
        stored.Status.ShouldBe(ContactRequestStatus.Spam);

        var pending = await SystemAsync(s => s.GetPendingEmailsAsync(DateTimeOffset.UtcNow.AddDays(-1), 100, Token));
        pending.ShouldNotContain(r => r.Id == stored.Id);
    }

    [Fact]
    public async Task Invalid_input_is_refused_with_field_messages()
    {
        var refused = await Should.ThrowAsync<ValidationException>(() => SystemAsync(s => s.SubmitAsync(
            new SubmitContactRequest { Name = "x", Phone = "12", Topic = string.Empty, IpAddress = "203.0.113.1" }, Token)));
        refused.Errors.Keys.ShouldBe(["Name", "Phone", "Topic"], ignoreOrder: true);
    }

    [Fact]
    public async Task The_admin_reads_handles_and_deletes_a_request()
    {
        var phone = UniquePhone();
        await SubmitAsync(phone);
        long id;
        await using (var context = database.CreateContext())
        {
            id = (await context.Set<ContactRequest>().OrderByDescending(r => r.Id).FirstAsync(r => r.Phone == phone, Token)).Id;
        }

        var unreadBefore = await AdminAsync(s => s.GetUnreadCountAsync(Token));
        var pending = await SystemAsync(s => s.GetPendingEmailsAsync(DateTimeOffset.UtcNow.AddMinutes(-5), 100, Token));
        pending.ShouldContain(r => r.Id == id);
        await SystemAsync(async s => { await s.MarkEmailedAsync(id, Token); return true; });
        (await SystemAsync(s => s.GetPendingEmailsAsync(DateTimeOffset.UtcNow.AddMinutes(-5), 100, Token))).ShouldNotContain(r => r.Id == id);

        var opened = await AdminAsync(s => s.GetAsync(id, Token));
        opened.Status.ShouldBe(ContactRequestStatus.Read);
        opened.EmailSentAt.ShouldNotBeNull();
        (await AdminAsync(s => s.GetUnreadCountAsync(Token))).ShouldBe(unreadBefore - 1);

        await AdminAsync(async s => { await s.UpdateAsync(id, ContactRequestStatus.Replied, "Called back", Token); return true; });
        var list = await AdminAsync(s => s.ListAsync(new ContactRequestQuery { Status = ContactRequestStatus.Replied, Search = phone }, Token));
        list.Items.ShouldContain(r => r.Id == id);

        await AdminAsync(async s => { await s.DeleteAsync(id, Token); return true; });
        await Should.ThrowAsync<NotFoundException>(() => AdminAsync(s => s.GetAsync(id, Token)));
        await using (var context = database.CreateContext())
        {
            (await context.Set<ContactRequest>().AnyAsync(r => r.Id == id, Token)).ShouldBeFalse("deleting is for good");
        }
    }

    private static string UniquePhone() => "079" + Random.Shared.Next(1_000_000, 9_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private Task<ContactSubmitOutcome> SubmitAsync(string phone, string name = "Integration visitor", string? message = null) =>
        SystemAsync(s => s.SubmitAsync(
            new SubmitContactRequest
            {
                Name = name,
                Phone = phone,
                Topic = "General question",
                Message = message,
                Language = "ar",
                IpAddress = $"it-{Guid.NewGuid():N}"[..20],
                UserAgent = "integration",
            },
            Token));

    private async Task<T> SystemAsync<T>(Func<IContactRequestService, Task<T>> call)
    {
        await using var scope = database.SharedApi.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<IContactRequestService>());
    }

    private Task<T> AdminAsync<T>(Func<IContactRequestService, Task<T>> call) => database.SharedApi.AsUserAsync(Admin, call);
}
