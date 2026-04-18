using Moq;
using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class InviteMemberUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo;
    private Mock<IUserRepository> _userRepo;
    private Mock<IEmailService> _emailService;
    private InviteMemberUseCase _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyMember _requester = null!;
    private const string BaseUrl = "https://app.operix.com";

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _userRepo = new Mock<IUserRepository>();
        _emailService = new Mock<IEmailService>();
        _sut = new InviteMemberUseCase(_memberRepo.Object, _userRepo.Object, _emailService.Object);

        _requester = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = _requesterId,
            CompanyId = _companyId,
            Role = CompanyRole.Owner,
            Status = MemberStatus.Active
        };

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_requesterId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_requester);

        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _memberRepo.Setup(r => r.UpdateAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _emailService.Setup(e => e.SendInviteEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task InviteMember_NewUser_CreatesMemberAndSendsEmail()
    {
        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        _memberRepo.Verify(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()), Times.Once);
        _emailService.Verify(e => e.SendInviteEmailAsync("newuser@example.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task InviteMember_NewUser_NewMemberHasStatusInvited()
    {
        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Manager);
        CompanyMember? capturedMember = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => capturedMember = m)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        Assert.That(capturedMember!.Status, Is.EqualTo(MemberStatus.Invited));
        Assert.That(capturedMember.Role, Is.EqualTo(CompanyRole.Manager));
        Assert.That(capturedMember.InviteToken, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task InviteMember_NewUser_InviteExpiresAt72Hours()
    {
        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);
        CompanyMember? capturedMember = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => capturedMember = m)
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow.AddHours(72).AddSeconds(-5);
        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);
        var after = DateTime.UtcNow.AddHours(72).AddSeconds(5);

        Assert.That(capturedMember!.InviteExpiresAt, Is.InRange(before, after));
    }

    [Test]
    public async Task InviteMember_ExistingUserAlreadyInvited_ResendsByUpdatingToken()
    {
        var existingUser = new User { Id = Guid.NewGuid(), Email = "invited@example.com" };
        var invitedMember = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = existingUser.Id,
            CompanyId = _companyId,
            Role = CompanyRole.Technician,
            Status = MemberStatus.Invited,
            InviteToken = "old-token"
        };

        _userRepo.Setup(r => r.GetByEmailAsync("invited@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(existingUser.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitedMember);

        var request = new InviteMemberRequest("invited@example.com", CompanyRole.Manager);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        _memberRepo.Verify(r => r.UpdateAsync(It.Is<CompanyMember>(m => m.Id == invitedMember.Id), It.IsAny<CancellationToken>()), Times.Once);
        _memberRepo.Verify(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task InviteMember_ExistingUserAlreadyInvited_UpdatesTokenAndRole()
    {
        var existingUser = new User { Id = Guid.NewGuid(), Email = "invited@example.com" };
        var invitedMember = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = existingUser.Id,
            CompanyId = _companyId,
            Role = CompanyRole.Technician,
            Status = MemberStatus.Invited,
            InviteToken = "old-token"
        };

        _userRepo.Setup(r => r.GetByEmailAsync("invited@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(existingUser.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invitedMember);

        var request = new InviteMemberRequest("invited@example.com", CompanyRole.Manager);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        Assert.That(invitedMember.InviteToken, Is.Not.EqualTo("old-token"));
        Assert.That(invitedMember.Role, Is.EqualTo(CompanyRole.Manager));
    }

    [Test]
    public void InviteMember_ExistingActiveMember_ThrowsBusinessException()
    {
        var existingUser = new User { Id = Guid.NewGuid(), Email = "active@example.com" };
        var activeMember = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = existingUser.Id,
            CompanyId = _companyId,
            Status = MemberStatus.Active
        };

        _userRepo.Setup(r => r.GetByEmailAsync("active@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(existingUser.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeMember);

        var request = new InviteMemberRequest("active@example.com", CompanyRole.Technician);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl));
        Assert.That(ex!.Message, Does.Contain("membro"));
    }

    [Test]
    public void InviteMember_RequesterNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_requesterId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl));
    }

    [Test]
    public void InviteMember_RequesterNotOwner_ThrowsForbiddenException()
    {
        _requester.Role = CompanyRole.Manager;

        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);

        var ex = Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl));
        Assert.That(ex!.Message, Does.Contain("Proprietário"));
    }

    [Test]
    public void InviteMember_RequesterStatusInvited_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Invited;

        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl));
    }

    [Test]
    public async Task InviteMember_EmailWithUpperCase_NormalizesToLower()
    {
        var request = new InviteMemberRequest("NewUser@EXAMPLE.COM", CompanyRole.Technician);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        _emailService.Verify(e => e.SendInviteEmailAsync("newuser@example.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task InviteMember_ValidRequest_SendsEmailWithInviteLink()
    {
        var request = new InviteMemberRequest("newuser@example.com", CompanyRole.Technician);
        string? capturedLink = null;
        _emailService.Setup(e => e.SendInviteEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, link, _, _) => capturedLink = link)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_requesterId, _companyId, request, BaseUrl);

        Assert.That(capturedLink, Does.StartWith(BaseUrl));
        Assert.That(capturedLink, Does.Contain("token="));
    }
}
