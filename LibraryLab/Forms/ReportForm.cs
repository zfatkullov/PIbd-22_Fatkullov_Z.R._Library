using LibraryLab.Reports;

namespace LibraryLab.Forms;

internal sealed class ReportForm : Form
{
    private readonly FlowLayoutPanel _fields = new()
    {
        AutoSize = true,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        Dock = DockStyle.Fill,
        Padding = new Padding(16)
    };
    private readonly Button _save = new() { Text = "Сохранить…", AutoSize = true };

    private ReportForm(string title)
    {
        Text = title;
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(380, 0);
        Controls.Add(_fields);
        AcceptButton = _save;
    }

    public static ReportForm ForCatalogs(LibraryReports reports)
    {
        var form = new ReportForm("Справочники Word");
        var choices = new[]
        {
            (Catalogs.Readers, form.AddChoice("Читатели")),
            (Catalogs.Librarians, form.AddChoice("Библиотекари")),
            (Catalogs.Publications, form.AddChoice("Литературные источники"))
        };
        form.ConfigureSave("docx", "Документ Word", "Справочники", path =>
        {
            var selected = choices.Where(choice => choice.Item2.Checked)
                .Aggregate((Catalogs)0, (flags, choice) => flags | choice.Item1);
            reports.ExportCatalogs(path, selected);
        });
        foreach (var (_, choice) in choices)
            choice.CheckedChanged += (_, _) => form._save.Enabled = choices.Any(x => x.Item2.Checked);
        return form;
    }

    public static ReportForm ForOperations(LibraryReports reports)
    {
        var form = new ReportForm("Операции Excel");
        var start = form.AddDate("Начало периода", DateTime.Today.AddDays(-30));
        var end = form.AddDate("Окончание периода", DateTime.Today);
        form.ConfigureSave("xlsx", "Книга Excel", "Выдачи и возвраты",
            path => reports.ExportOperations(path, start.Value, end.Value));
        return form;
    }

    public static ReportForm ForDistribution(LibraryReports reports)
    {
        var form = new ReportForm("Диаграмма PDF");
        var date = form.AddDate("Дата выдачи", DateTime.Today);
        form.ConfigureSave("pdf", "Документ PDF", "Выдачи по видам изданий",
            path => reports.ExportDistribution(path, date.Value));
        return form;
    }

    private CheckBox AddChoice(string title)
    {
        var choice = new CheckBox { Text = title, Checked = true, AutoSize = true };
        _fields.Controls.Add(choice);
        return choice;
    }

    private DateTimePicker AddDate(string title, DateTime value)
    {
        _fields.Controls.Add(new Label { Text = title, AutoSize = true });
        var picker = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = value };
        _fields.Controls.Add(picker);
        return picker;
    }

    private void ConfigureSave(string extension, string description, string filename, Action<string> export)
    {
        _save.Margin = new Padding(3, 12, 3, 3);
        _fields.Controls.Add(_save);
        _save.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog
            {
                Filter = $"{description} (*.{extension})|*.{extension}",
                DefaultExt = extension,
                AddExtension = true,
                OverwritePrompt = true,
                FileName = filename
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                if (!string.Equals(Path.GetExtension(dialog.FileName), "." + extension, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException($"Укажите расширение .{extension}.");
                export(dialog.FileName);
                MessageBox.Show(this, "Отчёт сохранён.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, "Ошибка формирования отчёта", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
    }
}
