using Moq;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangeQuoteStatusUseCaseTests
{
    private Mock<IQuoteRepository> _repo;
    private Mock<IServiceOrderRepository> _soRepo;
    private Mock<ICompanySettingsRepository> _settingsRepo;
    private ChangeQuoteStatusUseCase _sut;

    private readonly Guid _companyId = Guid.NewGuid();
    private Quote _quote = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IQuoteRepository>();
        _soRepo = new Mock<IServiceOrderRepository>();
        _settingsRepo = new Mock<ICompanySettingsRepository>();
        _sut = new ChangeQuoteStatusUseCase(_repo.Object, _soRepo.Object, _settingsRepo.Object);

        _quote = new Quote
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Number = "ORC-0001",
            ClientId = Guid.NewGuid(),
            ResponsibleId = Guid.NewGuid(),
            Description = "Manutenção",
            Status = QuoteStatus.Draft,
            ValidUntil = DateTime.UtcNow.AddDays(7),
            DiscountType = DiscountType.Fixed,
            Items = [],
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.GetByIdAsync(_quote.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_quote);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Quote>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompanySettings?)null);
    }

    [Test]
    public async Task ChangeStatus_DraftToSent_Succeeds()
    {
        var result = await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Sent), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(QuoteStatus.Sent));
    }

    [Test]
    public async Task ChangeStatus_SentToApproved_Succeeds()
    {
        _quote.Status = QuoteStatus.Sent;

        var result = await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(QuoteStatus.Approved));
    }

    [Test]
    public async Task ChangeStatus_SentToRejected_Succeeds()
    {
        _quote.Status = QuoteStatus.Sent;

        var result = await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Rejected), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(QuoteStatus.Rejected));
    }

    [Test]
    public void ChangeStatus_InvalidTransition_ThrowsBusinessException()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None));
    }

    [Test]
    public void ChangeStatus_AlreadyApproved_ThrowsBusinessException()
    {
        _quote.Status = QuoteStatus.Approved;

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Sent), CancellationToken.None));
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithAutoCreate_CreatesServiceOrder()
    {
        _quote.Status = QuoteStatus.Sent;
        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });
        _soRepo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        _soRepo.Verify(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithoutAutoCreate_DoesNotCreateServiceOrder()
    {
        _quote.Status = QuoteStatus.Sent;

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        _soRepo.Verify(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void ChangeStatus_NotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Quote?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync(_companyId, Guid.NewGuid(),
            new ChangeQuoteStatusRequest(QuoteStatus.Sent), CancellationToken.None));
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithAutoCreate_WithFixedDiscount_ServiceOrderUsesDiscountedTotal()
    {
        _quote.Status = QuoteStatus.Sent;
        _quote.Discount = 50m;
        _quote.DiscountType = DiscountType.Fixed;
        _quote.Items = [new QuoteItem { Id = Guid.NewGuid(), QuoteId = _quote.Id, Type = QuoteItemType.Service, Description = "Serviço", Quantity = 1, UnitPrice = 300m }];

        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });
        _soRepo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        ServiceOrder? captured = null;
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((so, _) => captured = so)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.TotalValue, Is.EqualTo(250m)); // 300 - 50 = 250
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithAutoCreate_WithPercentageDiscount_ServiceOrderUsesDiscountedTotal()
    {
        _quote.Status = QuoteStatus.Sent;
        _quote.Discount = 10m;
        _quote.DiscountType = DiscountType.Percentage;
        _quote.Items = [new QuoteItem { Id = Guid.NewGuid(), QuoteId = _quote.Id, Type = QuoteItemType.Service, Description = "Serviço", Quantity = 1, UnitPrice = 200m }];

        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });
        _soRepo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        ServiceOrder? captured = null;
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((so, _) => captured = so)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.TotalValue, Is.EqualTo(180m)); // 200 * (1 - 0.10) = 180
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithAutoCreate_WithDecimalPercentageDiscount_ServiceOrderUsesDiscountedTotal()
    {
        _quote.Status = QuoteStatus.Sent;
        _quote.Discount = 10.5m;
        _quote.DiscountType = DiscountType.Percentage;
        _quote.Items = [new QuoteItem { Id = Guid.NewGuid(), QuoteId = _quote.Id, Type = QuoteItemType.Service, Description = "Serviço", Quantity = 1, UnitPrice = 200m }];

        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });
        _soRepo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        ServiceOrder? captured = null;
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((so, _) => captured = so)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.TotalValue, Is.EqualTo(179m)); // 200 * (1 - 0.105) = 179
    }

    [Test]
    public async Task ChangeStatus_ApprovedWithAutoCreate_WithNoDiscount_ServiceOrderUsesSubtotal()
    {
        _quote.Status = QuoteStatus.Sent;
        _quote.Discount = 0m;
        _quote.Items = [new QuoteItem { Id = Guid.NewGuid(), QuoteId = _quote.Id, Type = QuoteItemType.Service, Description = "Serviço", Quantity = 2, UnitPrice = 100m }];

        _settingsRepo.Setup(r => r.GetByCompanyIdAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanySettings { QuoteAutoCreateOrder = true });
        _soRepo.Setup(r => r.CountByCompanyAsync(_companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        ServiceOrder? captured = null;
        _soRepo.Setup(r => r.AddAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()))
            .Callback<ServiceOrder, CancellationToken>((so, _) => captured = so)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, _quote.Id,
            new ChangeQuoteStatusRequest(QuoteStatus.Approved), CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.TotalValue, Is.EqualTo(200m)); // 2 * 100 = 200, sem desconto
    }
}
