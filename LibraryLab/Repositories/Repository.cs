using LibraryLab.Data;
using LibraryLab.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace LibraryLab.Repositories;

public abstract class Repository
{
    protected readonly DataContext Context;
    private readonly ILogger _logger;

    protected Repository(DataContext context, ILogger logger)
    {
        Context = context;
        _logger = logger.ForContext(GetType());
    }

    protected T Execute<T>(string operation, object? input, Func<T> action)
    {
        _logger.Information("{Operation}: input {@Input}", operation, input);
        try
        {
            var result = action();
            _logger.Information("{Operation}: result {@Result}", operation, result);
            return result;
        }
        catch (DbUpdateException exception)
        {
            _logger.Error(exception, "{Operation} failed", operation);
            throw new InvalidOperationException(
                "Не удалось сохранить изменения. Проверьте уникальность номеров и связи с другими записями.", exception);
        }
        catch (Exception exception)
        {
            _logger.Error(exception, "{Operation} failed", operation);
            throw;
        }
        finally
        {
            Context.ChangeTracker.Clear();
        }
    }
}

public abstract class CatalogRepository<T> : Repository where T : Entity
{
    protected CatalogRepository(DataContext context, ILogger logger) : base(context, logger) { }

    public IReadOnlyList<T> GetAll() => Execute("GetAll", typeof(T).Name,
        () => (IReadOnlyList<T>)Context.Set<T>().AsNoTracking().ToList());

    public T? GetById(Guid id) => Execute("GetById", id,
        () => Context.Set<T>().AsNoTracking().SingleOrDefault(x => x.Id == id));

    public void Create(T entity) => Execute("Create", entity, () =>
    {
        ArgumentNullException.ThrowIfNull(entity);
        Context.Set<T>().Add(entity);
        return Context.SaveChanges();
    });

    public void Update(T entity) => Execute("Update", entity, () =>
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!Context.Set<T>().Any(x => x.Id == entity.Id))
            throw new InvalidOperationException("Запись не найдена.");
        Context.Set<T>().Update(entity);
        return Context.SaveChanges();
    });

    public void Delete(Guid id) => Execute("Delete", id, () =>
    {
        Validation.Identifier(id);
        var entity = Context.Set<T>().Find(id)
            ?? throw new InvalidOperationException("Запись не найдена.");
        Context.Set<T>().Remove(entity);
        return Context.SaveChanges();
    });
}
