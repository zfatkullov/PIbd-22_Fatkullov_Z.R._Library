using LibraryLab.Data;
using LibraryLab.Entities;
using LibraryLab.Interfaces;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public sealed class PublicationRepository : CatalogRepository<Publication>, IPublicationRepository
{
    public PublicationRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public Publication? FindByInventoryNumber(string inventoryNumber) => Execute("FindByInventoryNumber", inventoryNumber,
        () => Context.Set<Publication>().AsNoTracking().SingleOrDefault(x => x.InventoryNumber == inventoryNumber));
}
