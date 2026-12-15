using System.Data;
using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class LoanRepository : Repository, ILoanRepository
{
    public LoanRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public IReadOnlyList<Loan> GetAll() => Execute("GetAll", null,
        () => (IReadOnlyList<Loan>)Context.Loans.AsNoTracking().OrderByDescending(x => x.IssuedOn).ToList());

    public Loan? GetById(Guid id) => Execute("GetById", id,
        () => Context.Loans.AsNoTracking().SingleOrDefault(x => x.Id == id));

    public void Create(Loan loan, IEnumerable<Guid> publicationIds)
    {
        ArgumentNullException.ThrowIfNull(loan);
        ArgumentNullException.ThrowIfNull(publicationIds);
        var ids = publicationIds.ToArray();
        Execute("CreateLoan", new { loan, PublicationIds = ids }, () =>
        {
            if (ids.Length == 0 || ids.Distinct().Count() != ids.Length)
                throw new ArgumentException("Выберите источники без повторений.");
            using var transaction = Context.Database.BeginTransaction(IsolationLevel.Serializable);
            var reader = Context.Readers.SingleOrDefault(x => x.Id == loan.ReaderId)
                ?? throw new InvalidOperationException("Читатель не найден.");
            if (reader.CardExpiresOn.Date < loan.IssuedOn.Date)
                throw new InvalidOperationException("Читательский билет просрочен.");
            var librarian = Context.Librarians.SingleOrDefault(x => x.Id == loan.LibrarianId)
                ?? throw new InvalidOperationException("Библиотекарь не найден.");
            var publications = Context.Publications.Where(x => ids.Contains(x.Id)).ToList();
            if (publications.Count != ids.Length)
                throw new InvalidOperationException("Литературный источник не найден.");
            if (publications.Any(x => (librarian.AllowedSubjects & x.Subject) != x.Subject))
                throw new InvalidOperationException("Библиотекарь не может выдавать источники выбранной тематики.");
            if (Context.LoanItems.Any(x => ids.Contains(x.PublicationId) &&
                !Context.ReturnRecords.Any(r => r.LoanItemId == x.Id)))
                throw new InvalidOperationException("Один из источников уже выдан.");
            Context.Loans.Add(loan);
            Context.LoanItems.AddRange(ids.Select(id => LoanItem.Create(loan.Id, id)));
            var result = Context.SaveChanges();
            transaction.Commit();
            return result;
        });
    }

    public IReadOnlyList<Loan> GetOverdue(DateTime asOf) => Execute("GetOverdue", asOf,
        () => (IReadOnlyList<Loan>)Context.Loans.AsNoTracking().Where(loan => loan.DueOn < asOf.Date &&
            Context.LoanItems.Any(item => item.LoanId == loan.Id &&
                !Context.ReturnRecords.Any(record => record.LoanItemId == item.Id))).ToList());
}
