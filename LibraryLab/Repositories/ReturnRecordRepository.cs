using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class ReturnRecordRepository : Repository, IReturnRecordRepository
{
    public ReturnRecordRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public IReadOnlyList<ReturnRecord> GetAll() => Execute("GetAll", null,
        () => (IReadOnlyList<ReturnRecord>)Context.ReturnRecords.AsNoTracking()
            .OrderByDescending(x => x.ReturnedOn).ToList());

    public void Create(ReturnRecord record) => Execute("CreateReturn", record, () =>
    {
        ArgumentNullException.ThrowIfNull(record);
        var item = Context.LoanItems.SingleOrDefault(x => x.Id == record.LoanItemId)
            ?? throw new InvalidOperationException("Выданный источник не найден.");
        if (Context.ReturnRecords.Any(x => x.LoanItemId == item.Id))
            throw new InvalidOperationException("Источник уже возвращён.");
        var loan = Context.Loans.Single(x => x.Id == item.LoanId);
        if (record.ReturnedOn < loan.IssuedOn)
            throw new InvalidOperationException("Дата возврата раньше даты выдачи.");
        Context.ReturnRecords.Add(record);
        return Context.SaveChanges();
    });
}
