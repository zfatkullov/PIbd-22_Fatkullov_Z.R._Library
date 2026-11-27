using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace LibraryLab.Reports;

internal sealed class WordBuilder : IDisposable
{
    private readonly WordprocessingDocument _file;
    private readonly Body _body;

    public WordBuilder(string path)
    {
        _file = WordprocessingDocument.Create(path, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        _body = new Body();
        _file.AddMainDocumentPart().Document = new Document(_body);
    }

    public void AddTitle(string text) => _body.Append(Paragraph(text, bold: true));
    public void AddText(string text) => _body.Append(Paragraph(text, bold: false));

    public void AddTable(int[] widths, IEnumerable<string[]> rows)
    {
        var tableRows = rows.ToArray();
        if (widths.Length == 0 || tableRows.Length == 0 || tableRows.Any(row => row.Length != widths.Length))
            throw new ArgumentException("Число ячеек должно совпадать с числом столбцов.");

        var table = new Table(
            new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single },
                    new LeftBorder { Val = BorderValues.Single },
                    new BottomBorder { Val = BorderValues.Single },
                    new RightBorder { Val = BorderValues.Single },
                    new InsideHorizontalBorder { Val = BorderValues.Single },
                    new InsideVerticalBorder { Val = BorderValues.Single }),
                new TableLayout { Type = TableLayoutValues.Fixed }),
            new TableGrid(widths.Select(width => new GridColumn { Width = Width(width) })));

        var header = CreateRow(tableRows.First(), widths, bold: true);
        header.PrependChild(new TableRowProperties(new TableHeader()));
        table.Append(header);
        table.Append(tableRows.Skip(1).Select(row => CreateRow(row, widths, bold: false)));
        _body.Append(table);
    }

    private static TableRow CreateRow(string[] values, int[] widths, bool bold) =>
        new(values.Select((value, index) => new TableCell(
            new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = Width(widths[index]) }),
            Paragraph(value, bold))));

    private static string Width(int width) => width.ToString(CultureInfo.InvariantCulture);

    private static Paragraph Paragraph(string text, bool bold) =>
        new(new Run(new RunProperties(new Bold { Val = bold }), new Text(text)));

    public void Dispose() => _file.Dispose();
}
