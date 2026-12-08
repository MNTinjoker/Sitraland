using System.Collections.Concurrent;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Services.Implementations;

public sealed class ImageVariantService : IImageVariantService
{
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
        { "Products", "Site" };
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<int> AllowedWidths = new() { 160, 240, 320, 480, 640, 800, 960, 1280, 1600, 1920 };
    private const long MaxSourceBytes = 25 * 1024 * 1024;
    private const long MaxDecodedPixels = 50_000_000;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new(StringComparer.Ordinal);

    private readonly string _filesRoot;
    private readonly string _variantsRoot;

    public ImageVariantService(IWebHostEnvironment environment)
    {
        _filesRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "Files"));
        _variantsRoot = Path.GetFullPath(Path.Combine(_filesRoot, "Variants"));
    }

    public async Task<ImageVariantFile?> GetVariantAsync(
        string folder,
        string fileName,
        int requestedWidth,
        CancellationToken cancellationToken)
    {
        if (!AllowedFolders.Contains(folder) ||
            string.IsNullOrWhiteSpace(fileName) ||
            !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !AllowedExtensions.Contains(Path.GetExtension(fileName)) ||
            !AllowedWidths.Contains(requestedWidth))
        {
            return null;
        }

        var sourcePath = Path.GetFullPath(Path.Combine(_filesRoot, folder, fileName));
        if (!IsInside(_filesRoot, sourcePath) || !File.Exists(sourcePath))
            return null;

        var sourceInfo = new FileInfo(sourcePath);
        if (sourceInfo.Length <= 0 || sourceInfo.Length > MaxSourceBytes)
            return null;

        var sourceContentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };

        var variantDirectory = Path.Combine(_variantsRoot, folder);
        Directory.CreateDirectory(variantDirectory);

        // Source names are immutable GUIDs in normal operation. Including size and
        // last-write ticks also makes a replaced source produce a different cache key.
        var cacheName = $"{Path.GetFileNameWithoutExtension(fileName)}-{sourceInfo.Length}-{sourceInfo.LastWriteTimeUtc.Ticks}-{requestedWidth}.webp";
        var variantPath = Path.GetFullPath(Path.Combine(variantDirectory, cacheName));
        if (!IsInside(_variantsRoot, variantPath))
            return null;

        if (File.Exists(variantPath))
            return new ImageVariantFile(variantPath, "image/webp", true);

        var gate = Locks.GetOrAdd(variantPath, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(variantPath))
                return new ImageVariantFile(variantPath, "image/webp", true);

            await using var input = new FileStream(
                sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read,
                64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);

            using var image = await Image.LoadAsync<Rgba32>(input, cancellationToken);
            if (image.Width <= 0 || image.Height <= 0 ||
                (long)image.Width * image.Height > MaxDecodedPixels)
                return null;

            // Do not upscale small logos/icons. Returning the original avoids
            // creating a larger file and preserves its native format.
            if (image.Width <= requestedWidth)
                return new ImageVariantFile(sourcePath, sourceContentType, false);

            var targetHeight = Math.Max(1, (int)Math.Round(image.Height * (requestedWidth / (double)image.Width)));
            image.Mutate(context => context.Resize(new ResizeOptions
            {
                Size = new Size(requestedWidth, targetHeight),
                Mode = ResizeMode.Stretch,
                Sampler = KnownResamplers.Lanczos3
            }));

            var temporaryPath = variantPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var output = new FileStream(
                    temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await image.SaveAsync(output, new WebpEncoder { Quality = 80 }, cancellationToken);
                    await output.FlushAsync(cancellationToken);
                }

                // Keep the original when WebP does not actually reduce transfer size.
                if (new FileInfo(temporaryPath).Length >= sourceInfo.Length)
                    return new ImageVariantFile(sourcePath, sourceContentType, false);

                File.Move(temporaryPath, variantPath, overwrite: false);
                return new ImageVariantFile(variantPath, "image/webp", true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool IsInside(string root, string candidate)
    {
        var prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return candidate.StartsWith(prefix, OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal);
    }
}
