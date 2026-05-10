using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BRNDownloader.Core.Interfaces;

namespace BRNDownloader.Modules.VideoProcessor
{
    public class VideoProcessorModule : IVideoProcessorModule
    {
        public string Name => "VideoProcessor";
        public string DisplayName => "Video İşleme";
        public Version Version => new Version(1, 0, 0);
        public string Description => "Video kesme, kırpma, birleştirme ve format dönüşümü (ffmpeg tabanlı).";
        public bool IsLoaded { get; private set; }

        public IReadOnlyList<string> SupportedInputFormats { get; } = new List<string>
        {
            "mp4", "mkv", "webm", "avi", "mov", "flv", "wmv", "m4v", "3gp"
        };

        public IReadOnlyList<string> SupportedOutputFormats { get; } = new List<string>
        {
            "mp4", "mkv", "webm", "avi", "gif"
        };

        public Task InitializeAsync() { IsLoaded = true; return Task.CompletedTask; }
        public Task ShutdownAsync() { IsLoaded = false; return Task.CompletedTask; }

        public Task<bool> TrimAsync(string inputFile, string outputFile, string startTime, string endTime)
        {
            throw new NotImplementedException("Video servisi henüz eklenmedi.");
        }

        public Task<bool> CropAsync(string inputFile, string outputFile, int x, int y, int width, int height)
        {
            throw new NotImplementedException("Video servisi henüz eklenmedi.");
        }

        public Task<bool> ConcatAsync(IEnumerable<string> inputFiles, string outputFile)
        {
            throw new NotImplementedException("Video servisi henüz eklenmedi.");
        }

        public Task<bool> ConvertFormatAsync(string inputFile, string outputFile, string targetFormat)
        {
            throw new NotImplementedException("Video servisi henüz eklenmedi.");
        }
    }
}