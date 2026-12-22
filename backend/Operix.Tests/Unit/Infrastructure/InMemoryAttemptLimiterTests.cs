using Microsoft.Extensions.Options;
using Operix.Application.Interfaces;
using Operix.Infrastructure.Services;

namespace Operix.Tests.Unit.Infrastructure;

[TestFixture]
public class InMemoryAttemptLimiterTests
{
    private sealed class ManualClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private ManualClock _clock = null!;
    private InMemoryAttemptLimiter _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new ManualClock(new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero));
        _sut = new InMemoryAttemptLimiter(Options.Create(new AttemptLimitOptions
        {
            FailedLoginsPerEmail = 3,
            PasswordResetsPerEmail = 2,
            EmailWindowMinutes = 15
        }), _clock);
    }

    [Test]
    public void BelowLimit_IsNotBlocked()
    {
        _sut.Register(AttemptKind.FailedLogin, "ana@example.com");
        _sut.Register(AttemptKind.FailedLogin, "ana@example.com");

        Assert.That(_sut.RetryAfter(AttemptKind.FailedLogin, "ana@example.com"), Is.Null);
    }

    [Test]
    public void AtLimit_IsBlockedUntilWindowEnds()
    {
        for (var i = 0; i < 3; i++)
            _sut.Register(AttemptKind.FailedLogin, "ana@example.com");
        _clock.Now = _clock.Now.AddMinutes(5);

        Assert.That(_sut.RetryAfter(AttemptKind.FailedLogin, "ana@example.com"), Is.EqualTo(TimeSpan.FromMinutes(10)));
    }

    [Test]
    public void AfterWindow_IsReleased()
    {
        for (var i = 0; i < 3; i++)
            _sut.Register(AttemptKind.FailedLogin, "ana@example.com");
        _clock.Now = _clock.Now.AddMinutes(15);

        Assert.That(_sut.RetryAfter(AttemptKind.FailedLogin, "ana@example.com"), Is.Null);
    }

    [Test]
    public void KeysAndKindsAreCountedSeparately()
    {
        for (var i = 0; i < 3; i++)
            _sut.Register(AttemptKind.FailedLogin, "ana@example.com");

        Assert.That(_sut.RetryAfter(AttemptKind.FailedLogin, "bia@example.com"), Is.Null);
        Assert.That(_sut.RetryAfter(AttemptKind.PasswordResetRequest, "ana@example.com"), Is.Null);
    }

    [Test]
    public void SameEmailInOtherCase_CountsTogether()
    {
        _sut.Register(AttemptKind.PasswordResetRequest, "Ana@Example.com ");
        _sut.Register(AttemptKind.PasswordResetRequest, "ana@example.com");

        Assert.That(_sut.RetryAfter(AttemptKind.PasswordResetRequest, "ANA@EXAMPLE.COM"), Is.Not.Null);
    }
}
