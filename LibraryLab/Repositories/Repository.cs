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
