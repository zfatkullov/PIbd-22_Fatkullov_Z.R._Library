using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Entities.Enums;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class LibrarianRepository : CatalogRepository<Librarian>, ILibrarianRepository
{
    public LibrarianRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public IReadOnlyList<Librarian> FindBySubject(Subject subject) => Execute("FindBySubject", subject,
        () => (IReadOnlyList<Librarian>)Context.Librarians.AsNoTracking()
            .Where(x => (x.AllowedSubjects & subject) == subject).ToList());
}
