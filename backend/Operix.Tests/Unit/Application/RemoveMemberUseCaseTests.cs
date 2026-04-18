using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RemoveMemberUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo;
    private RemoveMemberUseCase _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _memberId = Guid.NewGuid();
    private CompanyMember _requester = null!;
    private CompanyMember _targetMember = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _sut = new RemoveMemberUseCase(_memberRepo.Object);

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
    public async Task RemoveMember_OwnerRemovingTechnician_SetsMemberStatusRemoved()
    {
        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId);

        Assert.That(_targetMember.Status, Is.EqualTo(MemberStatus.Removed));
        _memberRepo.Verify(r => r.UpdateAsync(_targetMember, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task RemoveMember_OwnerRemovingSecondOwner_Succeeds()
    {
        _targetMember.Role = CompanyRole.Owner;
        _memberRepo.Setup(r => r.CountActiveOwnersByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId);

        Assert.That(_targetMember.Status, Is.EqualTo(MemberStatus.Removed));
    }

    [Test]
    public void RemoveMember_RemovingLastOwner_ThrowsBusinessException()
    {
        _targetMember.Role = CompanyRole.Owner;
        _memberRepo.Setup(r => r.CountActiveOwnersByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
        Assert.That(ex!.Message, Does.Contain("último Proprietário").Or.Contain("Proprietário"));
    }

    [Test]
    public void RemoveMember_RequesterNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_requesterId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
    }

    [Test]
    public void RemoveMember_RequesterNotOwner_ThrowsForbiddenException()
    {
        _requester.Role = CompanyRole.Manager;

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
        Assert.That(ex!.Message, Does.Contain("Proprietário"));
    }

    [Test]
    public void RemoveMember_RequesterPartner_ThrowsForbiddenException()
    {
        _requester.Role = CompanyRole.Partner;

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
    }

    [Test]
    public void RemoveMember_RequesterStatusInvited_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Invited;

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
    }

    [Test]
    public void RemoveMember_RequesterStatusRemoved_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
    }

    [Test]
    public void RemoveMember_MemberNotFound_ThrowsNotFoundException()
    {
        _memberRepo.Setup(r => r.GetByIdAsync(_memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
        Assert.That(ex!.Message, Does.Contain("Membro"));
    }

    [Test]
    public void RemoveMember_MemberBelongsToDifferentCompany_ThrowsForbiddenException()
    {
        _targetMember.CompanyId = Guid.NewGuid();

        var ex = Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.ExecuteAsync(_requesterId, _companyId, _memberId));
        Assert.That(ex!.Message, Does.Contain("empresa"));
    }

    [Test]
    public async Task RemoveMember_NonOwnerTarget_DoesNotCheckOwnerCount()
    {
        _targetMember.Role = CompanyRole.Manager;

        await _sut.ExecuteAsync(_requesterId, _companyId, _memberId);

        _memberRepo.Verify(r => r.CountActiveOwnersByCompanyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
