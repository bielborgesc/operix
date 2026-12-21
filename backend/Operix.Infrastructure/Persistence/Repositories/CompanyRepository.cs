using Microsoft.EntityFrameworkCore;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Infrastructure.Persistence.Repositories;

public class CompanyRepository(AppDbContext db) : ICompanyRepository
{
    public async Task<List<(Company Company, CompanyRole Role)>> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await db.CompanyMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.Status == MemberStatus.Active)
            .Include(m => m.Company)
            .Select(m => new ValueTuple<Company, CompanyRole>(m.Company, m.Role))
            .ToListAsync(ct);

    public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Companies.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Company company, CancellationToken ct = default)
    {
        await db.Companies.AddAsync(company, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Company company, CancellationToken ct = default)
    {
        var entry = db.Companies.Update(company);
        // The counters are only changed by the atomic increments below; writing back the value
        // read earlier could move them backwards.
        entry.Property(c => c.LastServiceOrderNumber).IsModified = false;
        entry.Property(c => c.LastQuoteNumber).IsModified = false;
        entry.Property(c => c.LastSaleNumber).IsModified = false;
        await db.SaveChangesAsync(ct);
    }

    // UPDATE ... RETURNING locks the company row until the transaction ends,
    // so two requests can never receive the same number.
    public async Task<int> NextServiceOrderNumberAsync(Guid companyId, CancellationToken ct = default) =>
        (await db.Database.SqlQuery<int>($"""
            UPDATE "Companies" SET "LastServiceOrderNumber" = "LastServiceOrderNumber" + 1
            WHERE "Id" = {companyId}
            RETURNING "LastServiceOrderNumber" AS "Value"
            """).ToListAsync(ct)).Single();

    public async Task<int> NextQuoteNumberAsync(Guid companyId, CancellationToken ct = default) =>
        (await db.Database.SqlQuery<int>($"""
            UPDATE "Companies" SET "LastQuoteNumber" = "LastQuoteNumber" + 1
            WHERE "Id" = {companyId}
            RETURNING "LastQuoteNumber" AS "Value"
            """).ToListAsync(ct)).Single();

    public async Task<int> NextSaleNumberAsync(Guid companyId, CancellationToken ct = default) =>
        (await db.Database.SqlQuery<int>($"""
            UPDATE "Companies" SET "LastSaleNumber" = "LastSaleNumber" + 1
            WHERE "Id" = {companyId}
            RETURNING "LastSaleNumber" AS "Value"
            """).ToListAsync(ct)).Single();
}
