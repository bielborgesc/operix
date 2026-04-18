using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class AcceptInviteUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo;
    private Mock<IUserRepository> _userRepo;
    private AcceptInviteUseCase _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private const string ValidToken = "validtoken123";
    private CompanyMember _invitedMember = null!;
    private User _user = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _userRepo = new Mock<IUserRepository>();
        _sut = new AcceptInviteUseCase(_memberRepo.Object, _userRepo.Object);

        _invitedMember = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = Guid.Empty,
            CompanyId = Guid.NewGuid(),
            Role = CompanyRole.Technician,
            Status = MemberStatus.Invited,
            InviteToken = ValidToken,
            InviteExpiresAt = DateTime.UtcNow.AddHours(24),
            CreatedAt = DateTime.UtcNow
        };

        _user = new User { Id = _userId, Name = "Alice", Email = "alice@example.com" };

        _memberRepo.Setup(r => r.GetByInviteTokenAsync(ValidToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_invitedMember);
        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_user);
        _memberRepo.Setup(r => r.UpdateAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task AcceptInvite_ValidToken_UpdatesMemberToActive()
    {
        await _sut.ExecuteAsync(ValidToken, _userId);

        Assert.That(_invitedMember.Status, Is.EqualTo(MemberStatus.Active));
    }

    [Test]
    public async Task AcceptInvite_ValidToken_SetsUserId()
    {
        await _sut.ExecuteAsync(ValidToken, _userId);

        Assert.That(_invitedMember.UserId, Is.EqualTo(_userId));
    }

    [Test]
    public async Task AcceptInvite_ValidToken_SetsJoinedAt()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        await _sut.ExecuteAsync(ValidToken, _userId);

        var after = DateTime.UtcNow.AddSeconds(1);
        Assert.That(_invitedMember.JoinedAt, Is.InRange(before, after));
    }

    [Test]
    public async Task AcceptInvite_ValidToken_ClearsInviteToken()
    {
        await _sut.ExecuteAsync(ValidToken, _userId);

        Assert.That(_invitedMember.InviteToken, Is.Null);
    }

    [Test]
    public async Task AcceptInvite_ValidToken_ClearsInviteExpiresAt()
    {
        await _sut.ExecuteAsync(ValidToken, _userId);

        Assert.That(_invitedMember.InviteExpiresAt, Is.Null);
    }

    [Test]
    public async Task AcceptInvite_ValidToken_CallsRepositoryUpdate()
    {
        await _sut.ExecuteAsync(ValidToken, _userId);

        _memberRepo.Verify(r => r.UpdateAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void AcceptInvite_TokenNotFound_ThrowsNotFoundException()
    {
        _memberRepo.Setup(r => r.GetByInviteTokenAsync("invalid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync("invalid-token", _userId));
        Assert.That(ex!.Message, Does.Contain("Convite"));
    }

    [Test]
    public void AcceptInvite_MemberStatusActive_ThrowsBusinessException()
    {
        _invitedMember.Status = MemberStatus.Active;

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ValidToken, _userId));
        Assert.That(ex!.Message, Does.Contain("utilizado"));
    }

    [Test]
    public void AcceptInvite_MemberStatusRemoved_ThrowsBusinessException()
    {
        _invitedMember.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ValidToken, _userId));
    }

    [Test]
    public void AcceptInvite_InviteExpired_ThrowsBusinessException()
    {
        _invitedMember.InviteExpiresAt = DateTime.UtcNow.AddHours(-1);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ValidToken, _userId));
        Assert.That(ex!.Message, Does.Contain("expirou"));
    }

    [Test]
    public void AcceptInvite_InviteExpiresAtExactlyNow_ThrowsBusinessException()
    {
        _invitedMember.InviteExpiresAt = DateTime.UtcNow.AddSeconds(-1);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(ValidToken, _userId));
    }

    [Test]
    public void AcceptInvite_UserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(ValidToken, _userId));
        Assert.That(ex!.Message, Does.Contain("Usuário"));
    }
}
