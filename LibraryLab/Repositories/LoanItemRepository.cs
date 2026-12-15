using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class LoanItemRepository : Repository, ILoanItemRepository
{
    public LoanItemRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public IReadOnlyList<LoanItem> GetByLoan(Guid loanId) => Execute("GetByLoan", loanId,
        () => (IReadOnlyList<LoanItem>)Context.LoanItems.AsNoTracking().Where(x => x.LoanId == loanId).ToList());

    public IReadOnlyList<LoanItem> GetOutstanding() => Execute("GetOutstanding", null,
        () => (IReadOnlyList<LoanItem>)Context.LoanItems.AsNoTracking()
            .Where(x => !Context.ReturnRecords.Any(r => r.LoanItemId == x.Id)).ToList());

    public LoanItem? GetById(Guid id) => Execute("GetById", id,
        () => Context.LoanItems.AsNoTracking().SingleOrDefault(x => x.Id == id));
}
