using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class UpdateMemberRoleUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo;
    private UpdateMemberRoleUseCase _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _memberId = Guid.NewGuid();
    private CompanyMember _requester = null!;
    private CompanyMember _targetMember = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _sut = new UpdateMemberRoleUseCase(_memberRepo.Object);

        _requester = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = _requesterId,
            CompanyId = _companyId,
            Role = CompanyRole.Owner,
            Status = MemberStatus.Active
        };

        _targetMember = new CompanyMember
        {
            Id = _memberId,
            UserId = Guid.NewGuid(),
            CompanyId = _companyId,
            Role = CompanyRole.Technician,
            Status = MemberStatus.Active
        };

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_requesterId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_requester);
        _memberRepo.Setup(r => r.GetByIdAsync(_memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_targetMember);
        _memberRepo.Setup(r => r.CountActiveOwnersByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        _memberRepo.Setup(r => r.UpdateAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task UpdateMemberRole_OwnerChangingTechnicianRole_UpdatesRoleSuccessfully()
    {
        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager);

        Assert.That(_targetMember.Role, Is.EqualTo(CompanyRole.Manager));
        _memberRepo.Verify(r => r.UpdateAsync(_targetMember, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateMemberRole_OwnerPromotingToOwner_Succeeds()
    {
        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Owner);

        Assert.That(_targetMember.Role, Is.EqualTo(CompanyRole.Owner));
    }

    [Test]
    public async Task UpdateMemberRole_DemotingOwnerWhenMultipleOwners_Succeeds()
    {
        _targetMember.Role = CompanyRole.Owner;
        _memberRepo.Setup(r => r.CountActiveOwnersByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager);

        Assert.That(_targetMember.Role, Is.EqualTo(CompanyRole.Manager));
    }

    [Test]
    public void UpdateMemberRole_DemotingLastOwner_ThrowsBusinessException()
    {
        _targetMember.Role = CompanyRole.Owner;
        _memberRepo.Setup(r => r.CountActiveOwnersByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
        Assert.That(ex!.Message, Does.Contain("Proprietário"));
    }

    [Test]
    public void UpdateMemberRole_RequesterNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_requesterId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
    }

    [Test]
    public void UpdateMemberRole_RequesterNotOwner_ThrowsForbiddenException()
    {
        _requester.Role = CompanyRole.Manager;

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Technician));
        Assert.That(ex!.Message, Does.Contain("Proprietário"));
    }

    [Test]
    public void UpdateMemberRole_RequesterStatusInvited_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Invited;

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
    }

    [Test]
    public void UpdateMemberRole_RequesterStatusRemoved_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
    }

    [Test]
    public void UpdateMemberRole_MemberNotFound_ThrowsNotFoundException()
    {
        _memberRepo.Setup(r => r.GetByIdAsync(_memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
        Assert.That(ex!.Message, Does.Contain("Membro"));
    }

    [Test]
    public void UpdateMemberRole_MemberBelongsToDifferentCompany_ThrowsForbiddenException()
    {
        _targetMember.CompanyId = Guid.NewGuid();

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Manager));
        Assert.That(ex!.Message, Does.Contain("empresa"));
    }

    [Test]
    public async Task UpdateMemberRole_NonOwnerMemberDemoted_DoesNotCheckOwnerCount()
    {
        _targetMember.Role = CompanyRole.Manager;

        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId, CompanyRole.Technician);

        _memberRepo.Verify(r => r.CountActiveOwnersByCompanyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
