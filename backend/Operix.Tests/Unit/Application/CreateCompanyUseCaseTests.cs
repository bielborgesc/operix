using Moq;
using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Companies;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateCompanyUseCaseTests
{
    private Mock<ICompanyRepository> _companyRepo;
    private Mock<ICompanyMemberRepository> _memberRepo;
    private Mock<IUserRepository> _userRepo;
    private CreateCompanyUseCase _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly User _user = new() { Id = Guid.NewGuid(), Name = "Alice", Email = "alice@example.com" };

    [SetUp]
    public void SetUp()
    {
        _companyRepo = new Mock<ICompanyRepository>();
        _memberRepo = new Mock<ICompanyMemberRepository>();
        _userRepo = new Mock<IUserRepository>();
        _sut = new CreateCompanyUseCase(_companyRepo.Object, _memberRepo.Object, _userRepo.Object, new Operix.Tests.Support.ImmediateUnitOfWork());

        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_user);
        _companyRepo.Setup(r => r.AddAsync(It.IsAny<Company>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task CreateCompany_ValidRequest_ReturnsCompanyResponse()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");

        var result = await _sut.ExecuteAsync(_userId, request);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Name, Is.EqualTo("Acme"));
        Assert.That(result.Segment, Is.EqualTo("Tech"));
        Assert.That(result.Phone, Is.EqualTo("11999999999"));
    }

    [Test]
    public async Task CreateCompany_ValidRequest_CompanyIdIsNotEmpty()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");

        var result = await _sut.ExecuteAsync(_userId, request);

        Assert.That(result.Id, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateCompany_ValidRequest_AddsCompanyToRepository()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");

        await _sut.ExecuteAsync(_userId, request);

        _companyRepo.Verify(r => r.AddAsync(It.IsAny<Company>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateCompany_ValidRequest_AddsMemberWithOwnerRoleAndActiveStatus()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");
        CompanyMember? capturedMember = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => capturedMember = m)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_userId, request);

        Assert.That(capturedMember, Is.Not.Null);
        Assert.That(capturedMember!.Role, Is.EqualTo(CompanyRole.Owner));
        Assert.That(capturedMember.Status, Is.EqualTo(MemberStatus.Active));
    }

    [Test]
    public async Task CreateCompany_ValidRequest_MemberJoinedAtIsSet()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");
        CompanyMember? capturedMember = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => capturedMember = m)
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow.AddSeconds(-1);
        await _sut.ExecuteAsync(_userId, request);
        var after = DateTime.UtcNow.AddSeconds(1);

        Assert.That(capturedMember!.JoinedAt, Is.InRange(before, after));
    }

    [Test]
    public async Task CreateCompany_ValidRequest_MemberLinkedToCorrectUser()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");
        CompanyMember? capturedMember = null;
        _memberRepo.Setup(r => r.AddAsync(It.IsAny<CompanyMember>(), It.IsAny<CancellationToken>()))
            .Callback<CompanyMember, CancellationToken>((m, _) => capturedMember = m)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_userId, request);

        Assert.That(capturedMember!.UserId, Is.EqualTo(_userId));
    }

    [Test]
    public async Task CreateCompany_NameWithSpaces_TrimsName()
    {
        var request = new CreateCompanyRequest("  Acme  ", "Tech", "11999999999");
        Company? capturedCompany = null;
        _companyRepo.Setup(r => r.AddAsync(It.IsAny<Company>(), It.IsAny<CancellationToken>()))
            .Callback<Company, CancellationToken>((c, _) => capturedCompany = c)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_userId, request);

        Assert.That(capturedCompany!.Name, Is.EqualTo("Acme"));
    }

    [Test]
    public void CreateCompany_EmptyName_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("", "Tech", "11999999999");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
        Assert.That(ex!.Message, Does.Contain("Nome"));
    }

    [Test]
    public void CreateCompany_WhitespaceName_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("   ", "Tech", "11999999999");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
    }

    [Test]
    public void CreateCompany_EmptySegment_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("Acme", "", "11999999999");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
        Assert.That(ex!.Message, Does.Contain("Segmento"));
    }

    [Test]
    public void CreateCompany_WhitespaceSegment_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("Acme", "  ", "11999999999");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
    }

    [Test]
    public void CreateCompany_EmptyPhone_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
        Assert.That(ex!.Message, Does.Contain("Telefone"));
    }

    [Test]
    public void CreateCompany_WhitespacePhone_ThrowsBusinessException()
    {
        var request = new CreateCompanyRequest("Acme", "Tech", "   ");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_userId, request));
    }

    [Test]
    public void CreateCompany_UserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var request = new CreateCompanyRequest("Acme", "Tech", "11999999999");

        var ex = Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_userId, request));
        Assert.That(ex!.Message, Does.Contain("Usuário"));
    }
}
