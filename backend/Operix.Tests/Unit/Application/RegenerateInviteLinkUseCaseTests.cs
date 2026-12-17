using Moq;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RegenerateInviteLinkUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo = null!;
    private RegenerateInviteLinkUseCase _sut = null!;
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyMember _invite = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        var links = new Mock<ILinkBuilder>();
        links.Setup(l => l.InviteLink(It.IsAny<string>())).Returns<string>(t => $"https://app.example/invite?token={t}");

        _invite = new CompanyMember
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Role = CompanyRole.Manager,
            Status = MemberStatus.Invited,
            InviteEmail = "novo@example.com",
            InviteTokenHash = "old-hash",
            InviteExpiresAt = DateTime.UtcNow.AddHours(-1)
        };

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_ownerId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyMember { UserId = _ownerId, CompanyId = _companyId, Role = CompanyRole.Owner, Status = MemberStatus.Active });
        _memberRepo.Setup(r => r.GetByIdAsync(_invite.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_invite);

        _sut = new RegenerateInviteLinkUseCase(_memberRepo.Object, links.Object);
    }

    [Test]
    public async Task Regenerate_PendingInvite_ReplacesTokenAndRenewsExpiry()
    {
        var result = await _sut.ExecuteAsync(_ownerId, _companyId, _invite.Id);

        var rawToken = result.InviteLink.Split("token=")[1];
        Assert.That(_invite.InviteTokenHash, Is.EqualTo(SecureToken.Hash(rawToken)));
        Assert.That(_invite.InviteTokenHash, Is.Not.EqualTo(rawToken));
        Assert.That(_invite.InviteExpiresAt, Is.GreaterThan(DateTime.UtcNow.AddHours(71)));
        _memberRepo.Verify(r => r.UpdateAsync(_invite, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Regenerate_ByNonOwner_ThrowsForbidden()
    {
        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(Guid.NewGuid(), _companyId, _invite.Id));
        _memberRepo.Verify(r => r.UpdateAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Regenerate_InviteOfAnotherCompany_ThrowsNotFound()
    {
        _invite.CompanyId = Guid.NewGuid();

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_ownerId, _companyId, _invite.Id));
    }

    [Test]
    public void Regenerate_ActiveMember_Throws()
    {
        _invite.Status = MemberStatus.Active;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_ownerId, _companyId, _invite.Id));
    }
}
