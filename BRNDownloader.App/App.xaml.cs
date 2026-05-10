using System.Windows;
using BRNDownloader.App.ViewModels;
using BRNDownloader.App.Views;
using BRNDownloader.Core;
using BRNDownloader.Core.Interfaces;
using BRNDownloader.Core.Services;
using BRNDownloader.Modules.AudioProcessor;
using BRNDownloader.Modules.AudioProcessor.Services;
using BRNDownloader.Modules.AudioProcessor.Views;
using BRNDownloader.Modules.MediaTranscription;
using BRNDownloader.Modules.Downloader;
using BRNDownloader.Modules.Downloader.Services;
using BRNDownloader.Modules.Downloader.Views;
using BRNDownloader.Modules.ImageProcessor;
using BRNDownloader.Modules.ImageProcessor.Services;
using BRNDownloader.Modules.ImageProcessor.Views;
using BRNDownloader.Modules.VideoProcessor;
using BRNDownloader.Modules.VideoProcessor.Services;
using BRNDownloader.Modules.VideoProcessor.Views;
using Microsoft.Extensions.DependencyInjection;

namespace BRNDownloader.App
{
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            services.AddSingleton<IFileSystemService, FileSystemService>();
            services.AddSingleton<IDownloadHistoryService, DownloadHistoryService>();
            services.AddSingleton<ModuleManager>();

            var moduleManager = new ModuleManager(services);

            var downloaderModule = new DownloaderModule();
            downloaderModule.SetServiceCollection(services);
            moduleManager.RegisterModule(downloaderModule);

            moduleManager.RegisterModule(new ImageProcessorModule());
            moduleManager.RegisterModule(new VideoProcessorModule());
            moduleManager.RegisterModule(new AudioProcessorModule());
            moduleManager.RegisterModule(new MediaTranscriptionModule());

            await moduleManager.InitializeAllAsync();
            _serviceProvider = moduleManager.BuildServiceProvider();

            var mainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(moduleManager)
            };
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.GetRequiredService<ModuleManager>().ShutdownAllAsync().Wait();
            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }
}