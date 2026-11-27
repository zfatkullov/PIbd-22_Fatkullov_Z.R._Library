using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;

namespace LibraryLab.Reports;

internal sealed class PdfBuilder
{
    private readonly Document _document = new();
    private readonly Section _section;

    public PdfBuilder()
    {
        var normal = _document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 11;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(6);
        _section = _document.AddSection();
    }

    public void AddTitle(string text)
    {
        var title = _section.AddParagraph(text);
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 18;
    }

    public void AddText(string text) => _section.AddParagraph(text);

    public void AddPieChart(IReadOnlyList<(string Label, int Count)> values)
    {
        if (values.Count == 0)
        {
            AddText("За выбранную дату выдач нет.");
            return;
        }

        var chart = new Chart(ChartType.Pie2D)
        {
            Width = Unit.FromCentimeter(15),
            Height = Unit.FromCentimeter(9)
        };
        chart.Format.Font.Name = "Arial";
        chart.HasDataLabel = true;
        chart.DataLabel.Type = DataLabelType.Percent;
        chart.DataLabel.Format = "0.0";
        var categories = chart.XValues.AddXSeries();
        var series = chart.SeriesCollection.AddSeries();
        foreach (var (label, count) in values)
        {
            categories.Add(label);
            series.Add(count);
        }
        chart.BottomArea.AddLegend().Format.Font.Name = "Arial";
        _section.Add(chart);
    }

    public void Save(string path)
    {
        var renderer = new PdfDocumentRenderer { Document = _document };
        renderer.RenderDocument();
        using var pdf = renderer.PdfDocument;
        pdf.Save(path);
    }
}
