using Moq;
using Operix.Application.DTOs.Members;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class InviteMemberUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private Mock<IUserRepository> _userRepo = null!;
    private Mock<ICompanyRepository> _companyRepo = null!;
    private Mock<IEmailService> _email = null!;
    private Mock<ILinkBuilder> _links = null!;
    private InviteMemberUseCase _sut = null!;

    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private string? _sentLink;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _userRepo = new Mock<IUserRepository>();
        _companyRepo = new Mock<ICompanyRepository>();
        _email = new Mock<IEmailService>();
        _links = new Mock<ILinkBuilder>();
        _sentLink = null;

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_ownerId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { UserId = _ownerId, CompanyId = _companyId, Role = CompanyRole.Owner, Status = MemberStatus.Active });
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Company { Id = _companyId, Name = "Oficina" });
        _links.Setup(l => l.InviteLink(It.IsAny<string>())).Returns<string>(t => $"https://app.example/invite?token={t}");
        _email.Setup(e => e.SendInviteEmailAsync(It.IsAny<string>(), It.IsAny<string>(), "Oficina", It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, link, _, _) => _sentLink = link);

        _sut = new InviteMemberUseCase(_memberRepo.Object, _userRepo.Object, _companyRepo.Object, _email.Object, _links.Object);
    }

    [Test]
    public async Task Invite_EmailWithoutAccount_CreatesPendingInviteWithoutUser()
    {
        CompanyMember? added = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => added = m);

        var result = await _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest(" Novo@Example.com ", CompanyRole.Technician));

        Assert.That(result.InviteLink, Is.EqualTo(_sentLink));
        Assert.That(added!.UserId, Is.Null);
        Assert.That(added.InviteEmail, Is.EqualTo("novo@example.com"));
        Assert.That(added.Status, Is.EqualTo(MemberStatus.Invited));
        var rawToken = _sentLink!.Split("token=")[1];
        Assert.That(added.InviteTokenHash, Is.EqualTo(SecureToken.Hash(rawToken)));
    }

    [Test]
    public async Task Invite_RemovedMember_ReusesTheSameRow()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "ex@example.com" };
        var removed = new CompanyMember { Id = Guid.NewGuid(), UserId = user.Id, CompanyId = _companyId, Status = MemberStatus.Removed };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(user.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(removed);

        await _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest(user.Email, CompanyRole.Manager));

        Assert.That(removed.Status, Is.EqualTo(MemberStatus.Invited));
        Assert.That(removed.Role, Is.EqualTo(CompanyRole.Manager));
        _memberRepo.Verify(r => r.UpdateAsync(removed, It.IsAny<CancellationToken>()), Times.Once);
        _memberRepo.Verify(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Invite_PendingInviteForSameEmail_IsRenewed()
    {
        var pending = new CompanyMember { Id = Guid.NewGuid(), CompanyId = _companyId, Status = MemberStatus.Invited, InviteEmail = "novo@example.com", InviteTokenHash = "old" };
        _memberRepo.Setup(r => r.GetPendingInviteByEmailAsync(_companyId, "novo@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(pending);

        await _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest("novo@example.com", CompanyRole.Partner));

        Assert.That(pending.InviteTokenHash, Is.Not.EqualTo("old"));
        _memberRepo.Verify(r => r.UpdateAsync(pending, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Invite_ActiveMember_Throws()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "ativo@example.com" };
        _userRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(user.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { UserId = user.Id, CompanyId = _companyId, Status = MemberStatus.Active });

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest(user.Email, CompanyRole.Manager)));
    }

    [Test]
    public void Invite_AsOwner_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest("novo@example.com", CompanyRole.Owner)));
    }

    [Test]
    public void Invite_ByNonOwner_ThrowsForbidden()
    {
        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(Guid.NewGuid(), _companyId, new InviteMemberRequest("novo@example.com", CompanyRole.Manager)));
    }

    [Test]
    public void Invite_InvalidEmail_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_ownerId, _companyId, new InviteMemberRequest("invalido", CompanyRole.Manager)));
    }
}
