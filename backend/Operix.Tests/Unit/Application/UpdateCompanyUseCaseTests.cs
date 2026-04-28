using Moq;
using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Companies;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class UpdateCompanyUseCaseTests
{
    private Mock<ICompanyRepository> _companyRepo;
    private Mock<ICompanyMemberRepository> _memberRepo;
    private UpdateCompanyUseCase _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyMember _activeMember = null!;
    private Company _company = null!;
    private UpdateCompanyRequest _validRequest = null!;

    [SetUp]
    public void SetUp()
    {
        _companyRepo = new Mock<ICompanyRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _sut = new UpdateCompanyUseCase(_companyRepo.Object, _memberRepo.Object);

        _activeMember = new CompanyMember
        {
            Id = Guid.NewGuid(),
            UserId = _userId,
            CompanyId = _companyId,
            Role = CompanyRole.Owner,
            Status = MemberStatus.Active
        };

        _company = new Company
        {
            Id = _companyId,
            Name = "Old Name",
            Segment = "Old Segment",
            Phone = "11000000000",
            CreatedAt = DateTime.UtcNow
        };

        _validRequest = new UpdateCompanyRequest(
            "New Name", null, null, "New Segment", "11999999999",
            null, null, null, null, null, null, null, null, null, null);

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_activeMember);
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_company);
        _companyRepo.Setup(r => r.UpdateAsync(It.IsAny<Company>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task UpdateCompany_OwnerActiveMember_ReturnsUpdatedCompanyResponse()
    {
        var result = await _sut.ExecuteAsync(_userId, _companyId, _validRequest);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Name, Is.EqualTo("New Name"));
        Assert.That(result.Segment, Is.EqualTo("New Segment"));
        Assert.That(result.Phone, Is.EqualTo("11999999999"));
    }

    [Test]
    public async Task UpdateCompany_PartnerActiveMember_ReturnsUpdatedCompanyResponse()
    {
        _activeMember.Role = CompanyRole.Partner;

        var result = await _sut.ExecuteAsync(_userId, _companyId, _validRequest);

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public async Task UpdateCompany_ValidRequest_CallsRepositoryUpdate()
    {
        await _sut.ExecuteAsync(_userId, _companyId, _validRequest);

        _companyRepo.Verify(r => r.UpdateAsync(It.IsAny<Company>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void UpdateCompany_MemberNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
    }

    [Test]
    public void UpdateCompany_MemberStatusRemoved_ThrowsForbiddenException()
    {
        _activeMember.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
    }

    [Test]
    public void UpdateCompany_MemberStatusInvited_ThrowsForbiddenException()
    {
        _activeMember.Status = MemberStatus.Invited;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
    }

    [Test]
    public void UpdateCompany_ManagerRole_ThrowsForbiddenException()
    {
        _activeMember.Role = CompanyRole.Manager;

        var ex = Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
        Assert.That(ex!.Message, Does.Contain("Proprietário").Or.Contain("Sócio"));
    }

    [Test]
    public void UpdateCompany_TechnicianRole_ThrowsForbiddenException()
    {
        _activeMember.Role = CompanyRole.Technician;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
    }

    [Test]
    public void UpdateCompany_CompanyNotFound_ThrowsNotFoundException()
    {
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Company?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_userId, _companyId, _validRequest));
        Assert.That(ex!.Message, Does.Contain("Empresa"));
    }

    [Test]
    public async Task UpdateCompany_NameWithSpaces_TrimsName()
    {
        var request = _validRequest with { Name = "  Trimmed Name  " };

        var result = await _sut.ExecuteAsync(_userId, _companyId, request);

        Assert.That(result.Name, Is.EqualTo("Trimmed Name"));
    }
}
