using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Font = DocumentFormat.OpenXml.Spreadsheet.Font;

namespace LibraryLab.Reports;

internal sealed class ExcelBuilder : IDisposable
{
    private const uint Normal = 0;
    private const uint Heading = 1;
    private const uint TableCell = 2;
    private const uint TableHeading = 3;

    private readonly SpreadsheetDocument _file;
    private readonly SheetData _data = new();

    public ExcelBuilder(string path)
    {
        _file = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var workbook = _file.AddWorkbookPart();
        var sheet = workbook.AddNewPart<WorksheetPart>();
        sheet.Worksheet = new Worksheet(_data);
        workbook.Workbook = new Workbook(new Sheets(new Sheet
        {
            Id = workbook.GetIdOfPart(sheet), SheetId = 1, Name = "Операции"
        }));
        workbook.AddNewPart<WorkbookStylesPart>().Stylesheet = new Stylesheet(
            new Fonts(new Font(), new Font(new Bold())),
            new Fills(new Fill(new PatternFill { PatternType = PatternValues.None }),
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 })),
            new Borders(new Border(), new Border(
                new LeftBorder { Style = BorderStyleValues.Thin },
                new RightBorder { Style = BorderStyleValues.Thin },
                new TopBorder { Style = BorderStyleValues.Thin },
                new BottomBorder { Style = BorderStyleValues.Thin },
                new DiagonalBorder())),
            new CellStyleFormats(new CellFormat()),
            new CellFormats(Format(0, 0), Format(1, 0), Format(0, 1), Format(1, 1)));
    }

    public void AddTitle(string text) => AddRow([text], Heading);
    public void AddText(string text) => AddRow([text], Normal);

    public void AddTable(string[] headers, double[] widths, IEnumerable<object?[]> rows, object?[] total)
    {
        var data = rows.ToArray();
        if (headers.Length == 0 || widths.Length != headers.Length ||
            total.Length != headers.Length || data.Any(row => row.Length != headers.Length))
            throw new ArgumentException("Число ячеек должно совпадать с числом столбцов.");

        _data.InsertBeforeSelf(new Columns(widths.Select((width, index) => new Column
        {
            Min = (uint)index + 1, Max = (uint)index + 1, Width = width, CustomWidth = true
        })));
        AddRow(headers, TableHeading);
        foreach (var row in data)
            AddRow(row, TableCell);
        AddRow(total, TableHeading);
    }

    private static CellFormat Format(uint fontId, uint borderId) =>
        new(new Alignment { Vertical = VerticalAlignmentValues.Center, WrapText = true })
        {
            FontId = fontId, FillId = 0, BorderId = borderId, NumberFormatId = 0, FormatId = 0,
            ApplyFont = true, ApplyBorder = true, ApplyAlignment = true
        };

    private void AddRow(IEnumerable<object?> values, uint style) =>
        _data.Append(new Row(values.Select(value => value switch
        {
            int number => new Cell
            {
                StyleIndex = style, DataType = CellValues.Number,
                CellValue = new CellValue(number.ToString(CultureInfo.InvariantCulture))
            },
            null => new Cell { StyleIndex = style },
            _ => new Cell
            {
                StyleIndex = style, DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(value.ToString()!) { Space = SpaceProcessingModeValues.Preserve })
            }
        })));

    public void Dispose() => _file.Dispose();
}
