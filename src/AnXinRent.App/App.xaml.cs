using System.Windows;
using AnXinRent.App.Services;
using AnXinRent.App.ViewModels;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Properties;
using AnXinRent.Infrastructure.Tenants;
using AnXinRent.Infrastructure.Contracts;

namespace AnXinRent.App;

public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var dataPaths = new AppDataPaths();
            var localStore = new SqliteLandlordProfileService(dataPaths);
            await localStore.InitializeAsync();

            var landlordPage = new LandlordProfilesPageViewModel(
                localStore.ProfileService,
                new WpfDialogService());
            var dialogService = new WpfDialogService();
            var propertiesPage = new PropertiesPageViewModel(
                new SqlitePropertyService(dataPaths),
                localStore.ProfileService,
                dialogService);
            var tenantService = new SqliteTenantService(dataPaths);
            var tenantsPage = new TenantsPageViewModel(tenantService, dialogService);
            var contractsPage = new ContractsPageViewModel(new SqliteContractService(dataPaths), dialogService);
            var window = new MainWindow(new MainWindowViewModel(landlordPage, propertiesPage, tenantsPage, contractsPage));
            MainWindow = window;
            window.Show();
        }
        catch (Exception)
        {
            MessageBox.Show(
                "安心收租没有成功启动。请确认数据目录可以访问，然后重新打开；如果仍然失败，请保留现场并联系开发人员。",
                "启动失败",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }
}
