using Moq;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class AcceptInviteUseCaseTests
{
    private const string RawToken = "invite-token";
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private Mock<IUserRepository> _userRepo = null!;
    private AcceptInviteUseCase _sut = null!;
    private CompanyMember _invite = null!;
    private User _user = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _userRepo = new Mock<IUserRepository>();
        _sut = new AcceptInviteUseCase(_memberRepo.Object, _userRepo.Object, new ImmediateUnitOfWork());

        _user = new User { Id = Guid.NewGuid(), Name = "Alice", Email = "alice@example.com" };
        _invite = new CompanyMember
        {
            Id = Guid.NewGuid(),
            CompanyId = Guid.NewGuid(),
            Role = CompanyRole.Technician,
            Status = MemberStatus.Invited,
            InviteEmail = "alice@example.com",
            InviteTokenHash = SecureToken.Hash(RawToken),
            InviteExpiresAt = DateTime.UtcNow.AddHours(24)
        };

        _memberRepo.Setup(r => r.GetByInviteTokenHashAsync(_invite.InviteTokenHash, It.IsAny<CancellationToken>())).ReturnsAsync(_invite);
        _userRepo.Setup(r => r.GetByIdAsync(_user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
    }

    [Test]
    public async Task Accept_InvitedEmail_ActivatesMembershipAndClearsToken()
    {
        await _sut.ExecuteAsync(RawToken, _user.Id);

        Assert.That(_invite.Status, Is.EqualTo(MemberStatus.Active));
        Assert.That(_invite.UserId, Is.EqualTo(_user.Id));
        Assert.That(_invite.InviteTokenHash, Is.Null);
        _memberRepo.Verify(r => r.UpdateAsync(_invite, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Accept_OtherUsersEmail_ThrowsForbiddenWithClearMessage()
    {
        _user.Email = "mallory@example.com";

        var ex = Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(RawToken, _user.Id));

        Assert.That(ex!.Message, Is.EqualTo(AcceptInviteUseCase.WrongEmailMessage));
        Assert.That(_invite.Status, Is.EqualTo(MemberStatus.Invited));
    }

    [Test]
    public async Task Accept_UserWithRemovedMembership_ReplacesOldRow()
    {
        var removed = new CompanyMember { Id = Guid.NewGuid(), UserId = _user.Id, CompanyId = _invite.CompanyId, Status = MemberStatus.Removed };
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_user.Id, _invite.CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync(removed);

        await _sut.ExecuteAsync(RawToken, _user.Id);

        _memberRepo.Verify(r => r.DeleteAsync(removed, It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(_invite.Status, Is.EqualTo(MemberStatus.Active));
    }

    [Test]
    public void Accept_AlreadyActiveMember_Throws()
    {
        var active = new CompanyMember { Id = Guid.NewGuid(), UserId = _user.Id, CompanyId = _invite.CompanyId, Status = MemberStatus.Active };
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_user.Id, _invite.CompanyId, It.IsAny<CancellationToken>())).ReturnsAsync(active);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, _user.Id));
    }

    [Test]
    public void Accept_ExpiredInvite_Throws()
    {
        _invite.InviteExpiresAt = DateTime.UtcNow.AddMinutes(-1);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, _user.Id));
    }

    [Test]
    public void Accept_UnknownToken_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync("other", _user.Id));
    }

    [Test]
    public void Accept_UsedInvite_Throws()
    {
        _invite.Status = MemberStatus.Active;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, _user.Id));
    }
}
