using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using BRNDownloader.Core;
using BRNDownloader.Modules.VideoProcessor.Services;
using Microsoft.Win32;

namespace BRNDownloader.Modules.VideoProcessor.ViewModels
{
    public class VideoProcessorViewModel : ViewModelBase
    {
        private readonly VideoProcessingService _service;

        public VideoProcessorViewModel(VideoProcessingService service)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            OutputFormats = new ObservableCollection<string> { "mp4", "mkv", "webm", "avi", "gif" };
            SelectedOutputFormat = "mp4";

            SelectInputFileCommand = new RelayCommand(SelectInputFile, () => !IsBusy);
            SelectOutputFileCommand = new RelayCommand(SelectOutputFile, () => !IsBusy);

            TrimCommand = new RelayCommand(
                async () => await ExecuteSafeAsync(TrimAsync),
                () => !IsBusy && !string.IsNullOrEmpty(InputFile) && !string.IsNullOrEmpty(OutputFile));

            CropCommand = new RelayCommand(
                async () => await ExecuteSafeAsync(CropAsync),
                () => !IsBusy && !string.IsNullOrEmpty(InputFile) && !string.IsNullOrEmpty(OutputFile));

            ConvertFormatCommand = new RelayCommand(
                async () => await ExecuteSafeAsync(ConvertFormatAsync),
                () => !IsBusy && !string.IsNullOrEmpty(InputFile) && !string.IsNullOrEmpty(OutputFile));

            ClearCommand = new RelayCommand(ClearAll, () => !IsBusy);

            OpenFolderCommand = new RelayCommand(
                OpenLastFolder,
                () => !string.IsNullOrEmpty(LastOutputFolder) && Directory.Exists(LastOutputFolder));
        }

        // ════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════

        private string? _inputFile;
        public string? InputFile
        {
            get => _inputFile;
            set { SetProperty(ref _inputFile, value); RaiseCanExecuteChanged(); }
        }

        private string? _outputFile;
        public string? OutputFile
        {
            get => _outputFile;
            set { SetProperty(ref _outputFile, value); RaiseCanExecuteChanged(); }
        }

        private string? _lastOutputFolder;
        public string? LastOutputFolder
        {
            get => _lastOutputFolder;
            private set { SetProperty(ref _lastOutputFolder, value); RaiseCanExecuteChanged(); }
        }

        public ObservableCollection<string> OutputFormats { get; }

        private string? _selectedOutputFormat;
        public string? SelectedOutputFormat
        {
            get => _selectedOutputFormat;
            set
            {
                if (SetProperty(ref _selectedOutputFormat, value))
                {
                    if (!string.IsNullOrEmpty(OutputFile))
                    {
                        string dir = Path.GetDirectoryName(OutputFile) ?? "";
                        string name = Path.GetFileNameWithoutExtension(OutputFile);
                        string ext = value ?? "mp4";
                        OutputFile = Path.Combine(dir, $"{name}.{ext}");
                    }
                }
            }
        }

        private string _trimStart = "00:00:00";
        public string TrimStart
        {
            get => _trimStart;
            set => SetProperty(ref _trimStart, value);
        }

        private string _trimEnd = "00:00:10";
        public string TrimEnd
        {
            get => _trimEnd;
            set => SetProperty(ref _trimEnd, value);
        }

        private int _cropX = 0;
        public int CropX { get => _cropX; set => SetProperty(ref _cropX, value); }

        private int _cropY = 0;
        public int CropY { get => _cropY; set => SetProperty(ref _cropY, value); }

        private int _cropWidth = 640;
        public int CropWidth { get => _cropWidth; set => SetProperty(ref _cropWidth, value); }

        private int _cropHeight = 480;
        public int CropHeight { get => _cropHeight; set => SetProperty(ref _cropHeight, value); }

        private string _statusText = "Hazır";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            private set { SetProperty(ref _isBusy, value); RaiseCanExecuteChanged(); }
        }

        // ════════════════════════════════════════════════════════════════
        // COMMANDS
        // ════════════════════════════════════════════════════════════════

        public ICommand SelectInputFileCommand { get; }
        public ICommand SelectOutputFileCommand { get; }
        public ICommand TrimCommand { get; }
        public ICommand CropCommand { get; }
        public ICommand ConvertFormatCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand OpenFolderCommand { get; }

        // ════════════════════════════════════════════════════════════════
        // DOSYA SEÇİM
        // ════════════════════════════════════════════════════════════════

        private void SelectInputFile()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Videolar|*.mp4;*.mkv;*.webm;*.avi;*.mov;*.flv;*.wmv"
            };

            if (dlg.ShowDialog() != true) return;

            InputFile = dlg.FileName;

            if (string.IsNullOrEmpty(OutputFile))
            {
                string dir = Path.GetDirectoryName(InputFile) ?? "";
                string name = Path.GetFileNameWithoutExtension(InputFile);
                OutputFile = Path.Combine(dir, $"{name}_islenmis.{SelectedOutputFormat}");
            }
        }

        private void SelectOutputFile()
        {
            var dlg = new SaveFileDialog
            {
                Filter = $"{SelectedOutputFormat} Dosyası|*.{SelectedOutputFormat}",
                FileName = string.IsNullOrEmpty(OutputFile) ? "" : Path.GetFileName(OutputFile)
            };

            if (dlg.ShowDialog() == true)
                OutputFile = dlg.FileName;
        }

        // ════════════════════════════════════════════════════════════════
        // KLASÖRÜ AÇ
        // ════════════════════════════════════════════════════════════════

        private void OpenLastFolder()
        {
            if (string.IsNullOrEmpty(LastOutputFolder) || !Directory.Exists(LastOutputFolder)) return;
            Process.Start(new ProcessStartInfo
            {
                FileName = LastOutputFolder,
                UseShellExecute = true
            });
        }

        // ════════════════════════════════════════════════════════════════
        // İŞLEM SARGICI
        // ════════════════════════════════════════════════════════════════

        private async Task ExecuteSafeAsync(Func<Task> operation)
        {
            IsBusy = true;
            try
            {
                await operation();
            }
            catch (Exception ex)
            {
                StatusText = "Hata!";
                MessageBox.Show(
                    $"Beklenmeyen hata:\n{ex.Message}",
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ════════════════════════════════════════════════════════════════
        // İŞLEMLER
        // FIX: OutputFile = null kaldırıldı — dosya seçimi korunuyor
        // FIX: Service exception fırlattığı için bool ok kontrolü kaldırıldı,
        //      başarısız durumda ExecuteSafeAsync yakalar
        // ════════════════════════════════════════════════════════════════

        private async Task TrimAsync()
        {
            if (string.IsNullOrEmpty(InputFile) || string.IsNullOrEmpty(OutputFile)) return;

            StatusText = "Kesiliyor...";
            await _service.TrimAsync(InputFile, OutputFile, TrimStart, TrimEnd);
            LastOutputFolder = Path.GetDirectoryName(OutputFile);
            StatusText = "Kesme tamamlandı!";

            MessageBox.Show("Video başarıyla kesildi.", "Sonuç",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async Task CropAsync()
        {
            if (string.IsNullOrEmpty(InputFile) || string.IsNullOrEmpty(OutputFile)) return;

            StatusText = "Kırpılıyor...";
            await _service.CropAsync(InputFile, OutputFile, CropX, CropY, CropWidth, CropHeight);
            LastOutputFolder = Path.GetDirectoryName(OutputFile);
            StatusText = "Kırpma tamamlandı!";

            MessageBox.Show("Video başarıyla kırpıldı.", "Sonuç",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async Task ConvertFormatAsync()
        {
            if (string.IsNullOrEmpty(InputFile) || string.IsNullOrEmpty(OutputFile)
                || string.IsNullOrEmpty(SelectedOutputFormat)) return;

            StatusText = "Dönüştürülüyor...";
            await _service.ConvertFormatAsync(InputFile, OutputFile, SelectedOutputFormat);
            LastOutputFolder = Path.GetDirectoryName(OutputFile);
            StatusText = "Dönüşüm tamamlandı!";

            // FIX: Dönüşüm sonrası OutputFile ve format sıfırla.
            // Çıktı .gif iken kesme/kırpma yapılırsa GIF ses kabul etmez → hata.
            // InputFile korunuyor — aynı videoyu tekrar seçmek gerekmez.
            OutputFile = null;
            SelectedOutputFormat = "mp4";

            MessageBox.Show("Format başarıyla dönüştürüldü.", "Sonuç",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ClearAll()
        {
            InputFile = null;
            OutputFile = null;
            StatusText = "Hazır";
            TrimStart = "00:00:00";
            TrimEnd = "00:00:10";
            CropX = 0;
            CropY = 0;
            CropWidth = 640;
            CropHeight = 480;
            LastOutputFolder = null;
        }

        // ════════════════════════════════════════════════════════════════
        // YARDIMCI
        // ════════════════════════════════════════════════════════════════

        private void RaiseCanExecuteChanged()
        {
            (SelectInputFileCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (SelectOutputFileCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (TrimCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (CropCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ConvertFormatCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (ClearCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (OpenFolderCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}