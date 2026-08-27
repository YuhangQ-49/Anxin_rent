using System.Windows;
using AnXinRent.App.Services;
using AnXinRent.App.ViewModels;
using AnXinRent.Infrastructure.Data;
using AnXinRent.Infrastructure.Landlords;
using AnXinRent.Infrastructure.Properties;
using AnXinRent.Infrastructure.Tenants;
using AnXinRent.Infrastructure.Contracts;
using AnXinRent.Infrastructure.Billing;
using AnXinRent.Infrastructure.Receipts;
using AnXinRent.Infrastructure.DataTools;
using AnXinRent.Infrastructure.Dashboard;
using AnXinRent.Infrastructure.Operations;
using AnXinRent.Infrastructure.Attachments;
using AnXinRent.Infrastructure.Settings;
using AnXinRent.Infrastructure.Statistics;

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
            var settingsService = new SqliteAppSettingsService(dataPaths);
            var savedSettings = await settingsService.GetAsync();
            if (savedSettings.HasPassword && new PasswordPromptWindow(settingsService).ShowDialog() != true)
            {
                Shutdown();
                return;
            }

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
            var billingPage = new BillingPageViewModel(new SqliteBillingService(dataPaths), dialogService);
            var receiptsPage = new ReceiptsPageViewModel(new SqliteReceiptService(dataPaths), new WpfReceiptPrinter());
            var backupService=new LocalBackupService(dataPaths);
            try { await backupService.CreateAutomaticBackupAsync(); } catch (Exception) { /* 启动不能因备份盘临时故障而失败。 */ }
            var searchPage=new SearchPageViewModel(new SqliteSearchService(dataPaths));
            var dataToolsPage=new DataToolsPageViewModel(new SimpleExcelExportService(dataPaths),backupService,new WpfFileDialogService(),dialogService);
            var dashboardPage=new DashboardPageViewModel(new SqliteDashboardService(dataPaths));await dashboardPage.RefreshAsync();
            var operationsPage=new OperationsPageViewModel(new SqliteOperationsService(dataPaths),dialogService);
            var attachmentsPage=new AttachmentsPageViewModel(new ManagedAttachmentService(dataPaths),new WpfFileDialogService(),new WindowsFileLauncher(),dialogService);
            var settingsPage=new SettingsPageViewModel(settingsService,new WpfFileDialogService(),dataPaths.BaseDirectory);
            var statisticsPage=new StatisticsPageViewModel(new SqliteStatisticsService(dataPaths));
            var window = new MainWindow(new MainWindowViewModel(dashboardPage, landlordPage, propertiesPage, tenantsPage, contractsPage, billingPage, receiptsPage, searchPage, dataToolsPage,operationsPage,attachmentsPage,statisticsPage,settingsPage));
            MainWindow = window;
            window.FontSize=savedSettings.LargeFont?18:15;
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
