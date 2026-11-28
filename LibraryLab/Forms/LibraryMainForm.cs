using LibraryLab.Reports;
using Unity;

namespace LibraryLab.Forms;

public partial class LibraryMainForm : Form
{
    private readonly IUnityContainer _container = null!;

    public LibraryMainForm()
    {
        InitializeComponent();
    }

    [InjectionConstructor]
    public LibraryMainForm(IUnityContainer container) : this()
    {
        _container = container ?? throw new ArgumentNullException(nameof(container));
        ReportsMenuItem.DropDownItems.Add("Справочники (Word)", null, (_, _) => OpenReport(ReportForm.ForCatalogs));
        ReportsMenuItem.DropDownItems.Add("Выдачи и возвраты (Excel)", null, (_, _) => OpenReport(ReportForm.ForOperations));
        ReportsMenuItem.DropDownItems.Add("Выдачи по видам изданий (PDF)", null, (_, _) => OpenReport(ReportForm.ForDistribution));
    }

    private void OpenReport(Func<LibraryReports, ReportForm> create)
    {
        using var form = create(_container.Resolve<LibraryReports>());
        form.ShowDialog(this);
    }

    private void OpenForm<T>() where T : Form
    {
        FormControls.Try(() =>
        {
            using var form = _container.Resolve<T>();
            form.ShowDialog(this);
        });
    }

    private void ReadersMenuItem_Click(object? sender, EventArgs e)
    {
        OpenForm<ReaderListForm>();
    }

    private void LibrariansMenuItem_Click(object? sender, EventArgs e)
    {
        OpenForm<LibrarianListForm>();
    }

    private void PublicationsMenuItem_Click(object? sender, EventArgs e)
    {
        OpenForm<PublicationListForm>();
    }

    private void LoansMenuItem_Click(object? sender, EventArgs e)
    {
        OpenForm<LoanListForm>();
    }

    private void ReturnsMenuItem_Click(object? sender, EventArgs e)
    {
        OpenForm<ReturnListForm>();
    }
}
