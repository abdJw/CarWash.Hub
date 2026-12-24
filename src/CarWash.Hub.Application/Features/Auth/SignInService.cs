using CarWash.Hub.Application.Abstractions.Persistence;
using CarWash.Hub.Application.Abstractions.Services;
using CarWash.Hub.Application.Exceptions;
using CarWash.Hub.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarWash.Hub.Application.Features.Auth;

/// <summary>Checks dashboard credentials and the sessions issued for them.</summary>
/// <remarks>Layer: Application. Issuing the cookie is the Web layer's job; this decides who may have one.</remarks>
public interface ISignInService
{
    /// <summary>Checks a user name (or e-mail address) and password.</summary>
    /// <param name="userName">What was typed as the user name.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user, or why not.</returns>
    Task<SignInResult> SignInAsync(string userName, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Re-checks a session: the user still exists, is active, is not locked out, and has the
    /// security stamp the session began with.
    /// </summary>
    /// <param name="userId">The session's user.</param>
    /// <param name="securityStamp">The session's stamp.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user as they are now, or null when the session must end.</returns>
    Task<AuthenticatedUser?> ValidateSessionAsync(Guid userId, Guid securityStamp, CancellationToken cancellationToken = default);
}

/// <summary>The default <see cref="ISignInService"/>.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>Lockout.</b> <see cref="SignInOptions.MaxFailedAttempts"/> wrong passwords in a row lock the
/// account for <see cref="SignInOptions.LockoutMinutes"/>; a success resets the count. A locked
/// account refuses even the right password until the lockout ends.
/// </para>
/// <para>
/// <b>No timing oracle.</b> An unknown user name still costs a password hash, so a failed sign-in
/// takes the same time whether or not the name exists.
/// </para>
/// <para>
/// <b>Sign-ins at the same moment.</b> Every attempt writes to the user's row, so two at once - a
/// double click on the button - collide, and the row version lets only one through. The other
/// starts over on the row as it is now, so both are answered, every wrong password is counted, and
/// a lockout that began in between still applies.
/// </para>
/// </remarks>
/// <param name="unitOfWork">Data access.</param>
/// <param name="passwordHasher">Verifies passwords.</param>
/// <param name="clock">Lockout windows.</param>
/// <param name="options">Lockout rules.</param>
/// <param name="logger">Logger.</param>
public sealed class SignInService(
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IDateTimeProvider clock,
    IOptions<SignInOptions> options,
    ILogger<SignInService> logger) : ISignInService
{
    // A real hash of a random value, verified against when the user does not exist, so that path
    // runs the same key derivation as a wrong password. Made by the injected hasher - a hash in any
    // other format would be rejected before the expensive part, which is the very leak to avoid.
    // Static, because computing it costs a sign-in; a race only computes it twice.
    private static string? s_decoyHash;

    // Whenever attempts collide, one of them gets through, so this many can arrive together. Beyond
    // that the sign-in fails; it never succeeds without having been recorded.
    private const int MaxTries = 10;

    private readonly SignInOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<SignInResult> SignInAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var name = userName?.Trim() ?? string.Empty;
        if (name.Length == 0 || name.Length > User.EmailMaxLength || string.IsNullOrEmpty(password))
        {
            return Failed();
        }

        // Starting over does not verify the same password against the same hash again: that is slow
        // on purpose, and only the row around it has changed.
        string? verifiedHash = null;
        var verified = PasswordCheck.Failed;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await TrySignInAsync(name, password, Verify, cancellationToken).ConfigureAwait(false);
            }
            catch (ConflictException) when (attempt < MaxTries)
            {
                unitOfWork.DiscardChanges();
            }
        }

        PasswordCheck Verify(string hash)
        {
            if (hash != verifiedHash)
            {
                verified = passwordHasher.Verify(hash, password);
                verifiedHash = hash;
            }

            return verified;
        }
    }

    // One attempt on the user's row as it is now. Throws ConflictException when another attempt
    // changed the row before this one was saved.
    private async Task<SignInResult> TrySignInAsync(
        string name, string password, Func<string, PasswordCheck> verify, CancellationToken cancellationToken)
    {
        var users = unitOfWork.Repository<User, Guid>();
        var user = await users.FirstOrDefaultAsync(new UserBySignInNameSpecification(name), cancellationToken).ConfigureAwait(false);

        if (user is null)
        {
            passwordHasher.Verify(s_decoyHash ??= passwordHasher.Hash(Guid.NewGuid().ToString("N")), password);
            return Failed();
        }

        var now = clock.UtcNow;
        if (user.LockoutEndAt is { } lockedUntil && lockedUntil > now)
        {
            return new SignInResult(null, SignInFailure.LockedOut, lockedUntil);
        }

        var check = verify(user.PasswordHash);
        if (check == PasswordCheck.Failed || !user.IsActive)
        {
            var result = RecordFailure(user, now);
            await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (result.Failure == SignInFailure.LockedOut)
            {
                logger.LogWarning("User {UserName} locked out until {LockedUntil} after repeated failed sign-ins", user.UserName, user.LockoutEndAt);
            }

            return result;
        }

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.Hash(password);
        }

        user.FailedSignInCount = 0;
        user.LockoutEndAt = null;
        user.LastSignInAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("User {UserName} signed in", user.UserName);
        return new SignInResult(ToAuthenticated(user), null, null);
    }

    /// <inheritdoc />
    public async Task<AuthenticatedUser?> ValidateSessionAsync(Guid userId, Guid securityStamp, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Repository<User, Guid>().GetByIdAsync(userId, cancellationToken).ConfigureAwait(false);

        if (user is null
            || !user.IsActive
            || user.SecurityStamp != securityStamp
            || (user.LockoutEndAt is { } lockedUntil && lockedUntil > clock.UtcNow))
        {
            return null;
        }

        return ToAuthenticated(user);
    }

    private static SignInResult Failed() => new(null, SignInFailure.InvalidCredentials, null);

    private static AuthenticatedUser ToAuthenticated(User user) => new(
        user.Id,
        user.UserName,
        user.DisplayName,
        user.Role,
        user.GasStationId,
        user.SecurityStamp,
        user.MustChangePassword);

    private SignInResult RecordFailure(User user, DateTimeOffset now)
    {
        user.FailedSignInCount++;

        if (user.FailedSignInCount < _options.MaxFailedAttempts)
        {
            return Failed();
        }

        user.FailedSignInCount = 0;
        user.LockoutEndAt = now.AddMinutes(_options.LockoutMinutes);
        return new SignInResult(null, SignInFailure.LockedOut, user.LockoutEndAt);
    }
}
