using LibraryLab.Data;
using Microsoft.Extensions.Configuration;
using Serilog;
using Unity.Lifetime;
using LibraryLab.Forms;
using LibraryLab.Repositories;
using LibraryLab.Interfaces;
using Unity;

namespace LibraryLab;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json").Build();
        Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(configuration).CreateLogger();
        try
        {
            using var container = CreateContainer();
            Application.Run(container.Resolve<LibraryMainForm>());
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "Application failed");
            MessageBox.Show(exception.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static IUnityContainer CreateContainer()
    {
        var container = new UnityContainer();
        container.RegisterInstance<IUnityContainer>(container);
        container.RegisterInstance<Serilog.ILogger>(Log.Logger);
        container.RegisterType<DataContext>(new ContainerControlledLifetimeManager());
        container.RegisterType<IReaderRepository, ReaderRepository>();
        container.RegisterType<ILibrarianRepository, LibrarianRepository>();
        container.RegisterType<IPublicationRepository, PublicationRepository>();
        container.RegisterType<ILoanRepository, LoanRepository>();
        container.RegisterType<ILoanItemRepository, LoanItemRepository>();
        container.RegisterType<IReturnRecordRepository, ReturnRecordRepository>();
        return container;
    }
}
