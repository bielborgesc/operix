using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Members;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetMembersUseCaseTests
{
    private Mock<ICompanyMemberRepository> _memberRepo;
    private GetMembersUseCase _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyMember _requester = null!;

    [SetUp]
    public void SetUp()
    {
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _sut = new GetMembersUseCase(_memberRepo.Object);

        _requester = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = _userId,
            CompanyId = _companyId,
            Role = CompanyRole.Owner,
            Status = MemberStatus.Active
        };

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_requester);

        _memberRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Test]
    public void GetMembers_Technician_ThrowsForbiddenBecauseEmailsAreNotForThem()
    {
        _requester.Role = CompanyRole.Technician;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
        _memberRepo.Verify(r => r.GetByCompanyIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetMembers_ActiveRequester_ReturnsEmptyList()
    {
        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetMembers_ActiveRequester_ReturnsMemberList()
    {
        var member1 = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            CompanyId = _companyId,
            Role = CompanyRole.Manager,
            Status = MemberStatus.Active,
            JoinedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            User = new User { Name = "Bob", Email = "bob@example.com" }
        };

        _memberRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([member1]);

        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].UserName, Is.EqualTo("Bob"));
        Assert.That(result[0].UserEmail, Is.EqualTo("bob@example.com"));
        Assert.That(result[0].Role, Is.EqualTo(CompanyRole.Manager));
    }

    [Test]
    public async Task GetMembers_ActiveRequester_MemberWithNullUser_ReturnsEmptyStrings()
    {
        var member1 = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            CompanyId = _companyId,
            Role = CompanyRole.Technician,
            Status = MemberStatus.Invited,
            CreatedAt = DateTime.UtcNow,
            User = null!
        };

        _memberRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([member1]);

        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result[0].UserName, Is.EqualTo(string.Empty));
        Assert.That(result[0].UserEmail, Is.EqualTo(string.Empty));
    }

    [Test]
    public void GetMembers_RequesterNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
    }

    [Test]
    public void GetMembers_RequesterStatusRemoved_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
    }

    [Test]
    public void GetMembers_RequesterStatusInvited_ThrowsForbiddenException()
    {
        _requester.Status = MemberStatus.Invited;

        var ex = Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
        Assert.That(ex!.Message, Does.Contain("acesso"));
    }
}
