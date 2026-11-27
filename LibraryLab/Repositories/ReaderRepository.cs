using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class ReaderRepository : CatalogRepository<Reader>, IReaderRepository
{
    public ReaderRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public Reader? FindByCardNumber(string cardNumber) => Execute("FindByCardNumber", cardNumber,
        () => Context.Set<Reader>().AsNoTracking().SingleOrDefault(x => x.CardNumber == cardNumber));
}
