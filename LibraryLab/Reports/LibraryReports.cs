using LibraryLab.Forms;
using LibraryLab.Interfaces;
using Serilog;

namespace LibraryLab.Reports;

[Flags]
public enum Catalogs
{
    Readers = 1,
    Librarians = 2,
    Publications = 4
}

public sealed class LibraryReports(
    IReaderRepository readers, ILibrarianRepository librarians, IPublicationRepository publications,
    ILoanRepository loans, ILoanItemRepository items, IReturnRecordRepository returns, ILogger logger)
{
    public void ExportCatalogs(string path, Catalogs catalogs) =>
        Export("Справочники Word", catalogs.ToString(), path, target =>
        {
            using var word = new WordBuilder(target);
            word.AddTitle("Справочники библиотеки");

            if (catalogs.HasFlag(Catalogs.Readers))
                AddCatalog(word, "Читатели", [4000, 2500, 2500], ["ФИО", "Номер билета", "Билет действителен до"],
                    readers.GetAll().OrderBy(x => x.FullName)
                        .Select(x => new[] { x.FullName, x.CardNumber, Date(x.CardExpiresOn) }));

            if (catalogs.HasFlag(Catalogs.Librarians))
                AddCatalog(word, "Библиотекари", [4000, 5000], ["ФИО", "Тематики"],
                    librarians.GetAll().OrderBy(x => x.FullName)
                        .Select(x => new[] { x.FullName, FormControls.SubjectCaption(x.AllowedSubjects) }));

            if (catalogs.HasFlag(Catalogs.Publications))
                AddCatalog(word, "Литературные источники", [3300, 1700, 1300, 2700],
                    ["Название", "Инвентарный номер", "Вид", "Тематика"],
                    publications.GetAll().OrderBy(x => x.Title).Select(x =>
                        new[] { x.Title, x.InventoryNumber, FormControls.KindCaption(x.Kind), FormControls.SubjectCaption(x.Subject) }));
        });

    public void ExportOperations(string path, DateTime from, DateTime to) =>
        Export("Операции Excel", $"{Date(from)} — {Date(to)}", path, target =>
        {
            if (from.Date > to.Date)
                throw new ArgumentException("Начало периода должно быть не позже окончания.");

            var issues = loans.GetAll().Where(loan => InRange(loan.IssuedOn, from, to))
                .SelectMany(loan => items.GetByLoan(loan.Id)
                    .Select(item => new Movement(item.PublicationId, true)));
            var returned = returns.GetAll().Where(record => InRange(record.ReturnedOn, from, to))
                .Select(record => new Movement(
                    (items.GetById(record.LoanItemId) ?? throw new InvalidOperationException("Позиция выдачи не найдена.")).PublicationId,
                    false));
            var rows = issues.Concat(returned).GroupBy(x => x.PublicationId)
                .Select(group => new
                {
                    Publication = publications.GetById(group.Key)
                        ?? throw new InvalidOperationException("Издание не найдено."),
                    Issued = group.Count(x => x.IsIssue),
                    Returned = group.Count(x => !x.IsIssue)
                })
                .OrderBy(row => row.Publication.Title)
                .ThenBy(row => row.Publication.InventoryNumber)
                .ToArray();

            using var excel = new ExcelBuilder(target);
            excel.AddTitle("Выдачи и возвраты по изданиям");
            excel.AddText($"Период: {Date(from)} — {Date(to)}");
            if (rows.Length == 0)
                excel.AddText("За выбранный период операций нет.");
            excel.AddTable(["Издание", "Инвентарный номер", "Выдано", "Возвращено"],
                [44, 23, 14, 16],
                rows.Select(row => new object?[] { row.Publication.Title, row.Publication.InventoryNumber,
                    row.Issued > 0 ? row.Issued : null, row.Returned > 0 ? row.Returned : null }),
                ["Итого", null, rows.Sum(row => row.Issued), rows.Sum(row => row.Returned)]);
        });

    public void ExportDistribution(string path, DateTime date) =>
        Export("Диаграмма PDF", Date(date), path, target =>
        {
            var values = loans.GetAll().Where(loan => loan.IssuedOn.Date == date.Date)
                .SelectMany(loan => items.GetByLoan(loan.Id))
                .Select(item => publications.GetById(item.PublicationId)
                    ?? throw new InvalidOperationException("Издание не найдено."))
                .GroupBy(publication => publication.Kind)
                .OrderBy(group => group.Key)
                .Select(group => (Label: FormControls.KindCaption(group.Key), Count: group.Count()))
                .ToArray();

            var pdf = new PdfBuilder();
            pdf.AddTitle("Выдачи по видам изданий");
            pdf.AddText($"Дата: {Date(date)}");
            pdf.AddPieChart(values);
            foreach (var (label, count) in values)
                pdf.AddText($"{label}: {count}");
            pdf.Save(target);
        });

    private static void AddCatalog(WordBuilder word, string title, int[] widths, string[] headers, IEnumerable<string[]> records)
    {
        var data = records.ToArray();
        word.AddTitle(title);
        word.AddTable(widths, data.Prepend(headers));
        if (data.Length == 0)
            word.AddText("Записей нет.");
    }

    private static bool InRange(DateTime date, DateTime from, DateTime to) =>
        date.Date >= from.Date && date.Date <= to.Date;

    private static string Date(DateTime date) => date.ToString("dd.MM.yyyy");

    private void Export(string report, string parameters, string path, Action<string> write)
    {
        string? temporaryPath = null;
        try
        {
            var destination = Path.GetFullPath(path);
            temporaryPath = Path.Combine(Path.GetDirectoryName(destination)!, $".report-{Guid.NewGuid():N}.tmp");
            write(temporaryPath);
            File.Move(temporaryPath, destination, overwrite: true);
            logger.Information("Сформирован отчёт {Report}. Параметры: {Parameters}", report, parameters);
        }
        catch (Exception error)
        {
            logger.Error(error, "Ошибка формирования отчёта {Report}. Параметры: {Parameters}", report, parameters);
            throw;
        }
        finally
        {
            if (temporaryPath != null && File.Exists(temporaryPath))
            {
                try { File.Delete(temporaryPath); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    logger.Warning(error, "Не удалось удалить временный файл отчёта");
                }
            }
        }
    }

    private sealed record Movement(Guid PublicationId, bool IsIssue);
}
