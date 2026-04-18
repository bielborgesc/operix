using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Companies;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class GetCompanyUseCaseTests
{
    private Mock<ICompanyRepository> _companyRepo;
    private Mock<ICompanyMemberRepository> _memberRepo;
    private GetCompanyUseCase _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _companyId = Guid.NewGuid();
    private CompanyMember _activeMember = null!;
    private Company _company = null!;

    [SetUp]
    public void SetUp()
    {
        _companyRepo = new Mock<ICompanyRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _sut = new GetCompanyUseCase(_companyRepo.Object, _memberRepo.Object);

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
            Name = "Acme Corp",
            Segment = "Tech",
            Phone = "11999999999",
            CreatedAt = DateTime.UtcNow
        };

        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_activeMember);
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_company);
    }

    [Test]
    public async Task GetCompany_ActiveMember_ReturnsCompanyResponse()
    {
        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Id, Is.EqualTo(_companyId));
        Assert.That(result.Name, Is.EqualTo("Acme Corp"));
    }

    [Test]
    public void GetCompany_MemberNotFound_ThrowsForbiddenException()
    {
        _memberRepo.Setup(r => r.GetByUserAndCompanyAsync(_userId, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanyMember?)null);

        var ex = Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
        Assert.That(ex!.Message, Does.Contain("acesso"));
    }

    [Test]
    public void GetCompany_MemberStatusInvited_ThrowsForbiddenException()
    {
        _activeMember.Status = MemberStatus.Invited;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
    }

    [Test]
    public void GetCompany_MemberStatusRemoved_ThrowsForbiddenException()
    {
        _activeMember.Status = MemberStatus.Removed;

        Assert.ThrowsAsync<ForbiddenException>(() => _sut.ExecuteAsync(_userId, _companyId));
    }

    [Test]
    public void GetCompany_CompanyNotFound_ThrowsNotFoundException()
    {
        _companyRepo.Setup(r => r.GetByIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Company?)null);

        var ex = Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_userId, _companyId));
        Assert.That(ex!.Message, Does.Contain("Empresa"));
    }

    [Test]
    public async Task GetCompany_ActiveMember_ReturnsCorrectFields()
    {
        _company.TradeName = "Acme";
        _company.Document = "12345678000100";
        _company.Email = "contact@acme.com";

        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result.TradeName, Is.EqualTo("Acme"));
        Assert.That(result.Document, Is.EqualTo("12345678000100"));
        Assert.That(result.Segment, Is.EqualTo("Tech"));
        Assert.That(result.Phone, Is.EqualTo("11999999999"));
        Assert.That(result.Email, Is.EqualTo("contact@acme.com"));
    }

    [Test]
    public async Task GetCompany_MemberWithPartnerRole_ReturnsCompanyResponse()
    {
        _activeMember.Role = CompanyRole.Partner;

        var result = await _sut.ExecuteAsync(_userId, _companyId);

        Assert.That(result, Is.Not.Null);
    }
}
