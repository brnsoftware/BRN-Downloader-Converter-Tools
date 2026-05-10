using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BRNDownloader.Modules.VideoProcessor.Services
{
    public class VideoProcessingService
    {
        private readonly string _ffmpegPath;

        public VideoProcessingService()
        {
            _ffmpegPath = FindFfmpeg();
        }

        private static string FindFfmpeg()
        {
            string[] paths =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe"),
                @"C:\ffmpeg\bin\ffmpeg.exe",
                "ffmpeg.exe"
            };
            foreach (var p in paths)
                if (File.Exists(p)) return p;
            return "ffmpeg.exe";
        }

        // ════════════════════════════════════════════════════════════════
        // VİDEO KESME
        // FIX: -c copy ses kaybına yol açabilir (MP4/AAC keyframe sorunu)
        //      Video stream'i copy, ses stream'ini AAC olarak encode et
        //      -avoid_negative_ts korundu (negatif timestamp sorununu önler)
        // ════════════════════════════════════════════════════════════════

        public async Task<bool> TrimAsync(string inputFile, string outputFile, string startTime, string endTime)
        {
            string duration = CalculateDuration(startTime, endTime);

            // Video: stream copy (hızlı), Ses: AAC encode (kayıpsız kesim)
            string args = $"-i \"{inputFile}\" -ss {startTime} -t {duration} " +
                          $"-c:v copy -c:a aac -b:a 192k -avoid_negative_ts 1 \"{outputFile}\" -y";
            return await RunFfmpegAsync(args);
        }

        // ════════════════════════════════════════════════════════════════
        // VİDEO KIRPMA
        // ════════════════════════════════════════════════════════════════

        public async Task<bool> CropAsync(string inputFile, string outputFile, int x, int y, int width, int height)
        {
            string args = $"-i \"{inputFile}\" -vf \"crop={width}:{height}:{x}:{y}\" -c:a copy \"{outputFile}\" -y";
            return await RunFfmpegAsync(args);
        }

        // ════════════════════════════════════════════════════════════════
        // BİRLEŞTİRME
        // ════════════════════════════════════════════════════════════════

        public async Task<bool> ConcatAsync(IEnumerable<string> inputFiles, string outputFile)
        {
            string tempList = Path.GetTempFileName() + ".txt";
            await File.WriteAllTextAsync(tempList, string.Join(Environment.NewLine,
                inputFiles.Select(f => $"file '{f.Replace("'", "'\\''")}'")));

            string args = $"-f concat -safe 0 -i \"{tempList}\" -c copy \"{outputFile}\" -y";
            bool result = await RunFfmpegAsync(args);

            try { File.Delete(tempList); } catch { /* Temp dosya silinemezse sessizce geç */ }
            return result;
        }

        // ════════════════════════════════════════════════════════════════
        // FORMAT DÖNÜŞÜMÜ
        // ════════════════════════════════════════════════════════════════

        public async Task<bool> ConvertFormatAsync(string inputFile, string outputFile, string targetFormat)
        {
            string codec = targetFormat switch
            {
                // FIX: GIF muxer sadece palettegen+paletteuse ile doğru çalışır.
                // -c:v gif kaldırıldı (muxer kendisi seçiyor), -loop 0 GIF container argümanı olarak bırakıldı.
                "gif" => "-vf \"fps=10,scale=480:-1:flags=lanczos,split[s0][s1];[s0]palettegen[p];[s1][p]paletteuse\" -loop 0",
                "mp4" => "-c:v libx264 -preset medium -crf 23 -c:a aac -b:a 128k",
                "mkv" => "-c:v libx264 -preset medium -crf 23 -c:a aac -b:a 128k",
                "webm" => "-c:v libvpx-vp9 -crf 30 -b:v 0 -c:a libopus",
                "avi" => "-c:v libxvid -q:v 3 -c:a libmp3lame -q:a 2",
                _ => "-c:v libx264 -preset medium -crf 23 -c:a aac -b:a 128k"
            };
            string args = $"-i \"{inputFile}\" {codec} \"{outputFile}\" -y";
            return await RunFfmpegAsync(args);
        }

        // ════════════════════════════════════════════════════════════════
        // FFMPEG ÇALIŞTIRICI
        // ════════════════════════════════════════════════════════════════

        private async Task<bool> RunFfmpegAsync(string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using var process = Process.Start(psi)
                ?? throw new InvalidOperationException("ffmpeg başlatılamadı. ffmpeg.exe uygulama klasöründe mevcut mu?");

            var stdoutBuilder = new StringBuilder();
            var stderrBuilder = new StringBuilder();

            process.OutputDataReceived += (_, e) => { if (e.Data != null) stdoutBuilder.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) stderrBuilder.AppendLine(e.Data); };

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                string errorMsg = stderrBuilder.ToString().Trim();
                throw new Exception($"ffmpeg hatası (exit {process.ExitCode}):\n{errorMsg}");
            }

            return true;
        }

        // ════════════════════════════════════════════════════════════════
        // YARDIMCI
        // ════════════════════════════════════════════════════════════════

        private static string CalculateDuration(string startTime, string endTime)
        {
            if (TimeSpan.TryParse(startTime, out TimeSpan start) &&
                TimeSpan.TryParse(endTime, out TimeSpan end) &&
                end > start)
            {
                return (end - start).ToString(@"hh\:mm\:ss");
            }
            return endTime;
        }
    }
}