using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Services.Implementations;

public sealed class ImageMigrationCoordinator
{
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
        { "Products", "Site" };
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp" };
    private const int MaxWebpBytes = 10 * 1024 * 1024;

    private readonly DatabaseContext _db;
    private readonly IImageService _imageService;
    private readonly string _filesRoot;

    public ImageMigrationCoordinator(DatabaseContext db, IImageService imageService, IWebHostEnvironment environment)
    {
        _db = db;
        _imageService = imageService;
        _filesRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "Files"));
    }

    public async Task<ImageMigrationInventory> GetInventoryAsync(CancellationToken cancellationToken)
    {
        var products = await _db.Products.AsNoTracking().Where(x => x.ImageFolderPath != null)
            .Select(x => x.ImageFolderPath!).ToListAsync(cancellationToken);
        var galleries = await _db.ProductGallerys.AsNoTracking().Select(x => x.ImageFolderPath)
            .ToListAsync(cancellationToken);
        var categories = await _db.Categories.AsNoTracking().Where(x => x.ImagePath != null)
            .Select(x => x.ImagePath!).ToListAsync(cancellationToken);
        var settings = await _db.SiteSettings.AsNoTracking().Where(x => x.Value != null)
            .Select(x => x.Value!).ToListAsync(cancellationToken);

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        void Count(IEnumerable<string?> paths)
        {
            foreach (var path in paths)
                if (!string.IsNullOrWhiteSpace(path))
                    counts[path] = counts.GetValueOrDefault(path) + 1;
        }
        Count(products);
        Count(galleries.Where(x => x != null).SelectMany(x => x!));
        Count(categories);
        Count(settings);

        var files = new List<ImageMigrationFile>();
        var missing = 0;
        foreach (var pair in counts)
        {
            if (!TryResolve(pair.Key, out var fullPath)) continue;
            if (!File.Exists(fullPath))
            {
                missing++;
                continue;
            }
            var responsiveDirectory = Path.Combine(_filesRoot, "Variants", pair.Key.Replace('\\', '/').Split('/')[0]);
            var baseName = Path.GetFileNameWithoutExtension(fullPath);
            var responsiveWidths = new[] { 160, 240, 320, 480, 640, 800, 960, 1280, 1600 };
            var responsiveVariantCount = responsiveWidths.Count(width =>
                File.Exists(Path.Combine(responsiveDirectory, $"{baseName}-{width}.webp")));
            files.Add(new ImageMigrationFile(
                pair.Key, new FileInfo(fullPath).Length, pair.Value, responsiveVariantCount));
        }

        return new ImageMigrationInventory(files.Count, files.Sum(x => x.SizeBytes), missing,
            files.OrderByDescending(x => x.SizeBytes).ToArray());
    }

    public async Task<ImageMigrationItemResult> SaveWebpAsync(
        string sourceRelativePath, string imageBase64, CancellationToken cancellationToken)
    {
        if (!TryResolve(sourceRelativePath, out var sourcePath))
            return new(sourceRelativePath, "skipped", 0, 0, "مسیر یا فرمت تصویر مجاز نیست.");

        if (!File.Exists(sourcePath))
            return new(sourceRelativePath, "missing", 0, 0, "فایل اصلی پیدا نشد.");

        var originalBytes = new FileInfo(sourcePath).Length;
        if (originalBytes <= 0)
            return new(sourceRelativePath, "missing", 0, 0, "فایل اصلی خالی است.");

        if (string.IsNullOrWhiteSpace(imageBase64) || imageBase64.Length > ((MaxWebpBytes + 2L) / 3L) * 4L + 256)
            throw new InvalidOperationException("نسخه WebP خالی یا بزرگ‌تر از حد مجاز است.");

        var payload = imageBase64;
        var comma = payload.IndexOf(',');
        if (comma >= 0) payload = payload[(comma + 1)..];

        byte[] webpBytes;
        try { webpBytes = Convert.FromBase64String(payload); }
        catch (FormatException) { throw new InvalidOperationException("داده WebP معتبر نیست."); }

        if (webpBytes.Length < 12 || webpBytes.Length > MaxWebpBytes ||
            !webpBytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) ||
            !webpBytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            throw new InvalidOperationException("فایل ارسالی یک تصویر WebP معتبر نیست.");

        if (webpBytes.LongLength >= originalBytes)
            return new(sourceRelativePath, "no-savings", originalBytes, webpBytes.LongLength,
                "نسخه WebP کوچک‌تر از تصویر اصلی نیست.");

        if (await CountReferencesAsync(sourceRelativePath, cancellationToken) == 0)
            return new(sourceRelativePath, "skipped", originalBytes, 0, "این تصویر دیگر در اطلاعات فعلی سایت استفاده نمی‌شود.");

        var folder = sourceRelativePath.Replace('\\', '/').Split('/')[0];
        var savedPath = _imageService.SaveBase64(payload, folder, ".webp", 2);

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            var products = await _db.Products.Where(x => x.ImageFolderPath == sourceRelativePath)
                .ToListAsync(cancellationToken);
            foreach (var product in products) product.ImageFolderPath = savedPath;

            var galleries = await _db.ProductGallerys.ToListAsync(cancellationToken);
            foreach (var gallery in galleries)
            {
                if (gallery.ImageFolderPath == null) continue;
                var changed = false;
                for (var i = 0; i < gallery.ImageFolderPath.Count; i++)
                {
                    if (string.Equals(gallery.ImageFolderPath[i], sourceRelativePath, StringComparison.OrdinalIgnoreCase))
                    {
                        gallery.ImageFolderPath[i] = savedPath;
                        changed = true;
                    }
                }
                if (changed) _db.Entry(gallery).Property(x => x.ImageFolderPath).IsModified = true;
            }

            var categories = await _db.Categories.Where(x => x.ImagePath == sourceRelativePath)
                .ToListAsync(cancellationToken);
            foreach (var category in categories) category.ImagePath = savedPath;

            var settings = await _db.SiteSettings.Where(x => x.Value == sourceRelativePath)
                .ToListAsync(cancellationToken);
            foreach (var setting in settings) setting.Value = savedPath;

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new(sourceRelativePath, "converted", originalBytes, webpBytes.LongLength, null);
        }
        catch
        {
            _imageService.TryDelete(savedPath);
            throw;
        }
    }

    public async Task<int> SaveResponsiveVariantsAsync(
        string sourceRelativePath,
        IReadOnlyCollection<ResponsiveImageVariantPayload> variants,
        CancellationToken cancellationToken)
    {
        if (!TryResolve(sourceRelativePath, out var sourcePath) || !File.Exists(sourcePath))
            throw new InvalidOperationException("مسیر تصویر اصلی معتبر نیست یا فایل وجود ندارد.");
        if (variants == null || variants.Count == 0 || variants.Count > 10)
            throw new InvalidOperationException("فهرست نسخه‌های واکنش‌گرا معتبر نیست.");

        var sourceSize = new FileInfo(sourcePath).Length;
        if (sourceSize <= 0 || sourceSize > 25 * 1024 * 1024)
            throw new InvalidOperationException("اندازه فایل اصلی برای تولید نسخه مناسب نیست.");

        var allowedWidths = new HashSet<int> { 160, 240, 320, 480, 640, 800, 960, 1280, 1600, 1920 };
        var folder = sourceRelativePath.Replace('\\', '/').Split('/')[0];
        var baseName = Path.GetFileNameWithoutExtension(sourceRelativePath);
        var targetDirectory = Path.Combine(_filesRoot, "Variants", folder);
        Directory.CreateDirectory(targetDirectory);
        var saved = 0;

        foreach (var variant in variants)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!allowedWidths.Contains(variant.Width))
                throw new InvalidOperationException("عرض نسخه تصویر مجاز نیست.");
            if (string.IsNullOrWhiteSpace(variant.ImageBase64) ||
                variant.ImageBase64.Length > 7 * 1024 * 1024)
                continue;

            var encoded = variant.ImageBase64;
            var comma = encoded.IndexOf(',');
            if (comma >= 0) encoded = encoded[(comma + 1)..];

            byte[] bytes;
            try { bytes = Convert.FromBase64String(encoded); }
            catch (FormatException) { throw new InvalidOperationException("داده نسخه WebP معتبر نیست."); }

            if (bytes.Length < 12 || bytes.Length > 5 * 1024 * 1024 ||
                !bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) ||
                !bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
                throw new InvalidOperationException("نسخه ارسالی یک تصویر WebP معتبر نیست.");

            // Keep only genuinely smaller derivatives; the source is never touched.
            if (bytes.LongLength >= sourceSize)
                continue;

            var destination = Path.Combine(targetDirectory, $"{baseName}-{variant.Width}.webp");
            var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await using (var stream = new FileStream(
                    temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await stream.WriteAsync(bytes, cancellationToken);
                    await stream.FlushAsync(cancellationToken);
                }
                File.Move(temporary, destination, overwrite: true);
                saved++;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        return saved;
    }

    private async Task<int> CountReferencesAsync(string path, CancellationToken cancellationToken)
    {
        var count = await _db.Products.AsNoTracking().CountAsync(x => x.ImageFolderPath == path, cancellationToken);
        count += await _db.Categories.AsNoTracking().CountAsync(x => x.ImagePath == path, cancellationToken);
        count += await _db.SiteSettings.AsNoTracking().CountAsync(x => x.Value == path, cancellationToken);
        var galleries = await _db.ProductGallerys.AsNoTracking().Select(x => x.ImageFolderPath).ToListAsync(cancellationToken);
        count += galleries.Sum(x => x?.Count(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) ?? 0);
        return count;
    }

    private bool TryResolve(string relativePath, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath)) return false;
        var segments = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 2 || !AllowedFolders.Contains(segments[0]) ||
            segments.Any(x => x is "." or "..") ||
            !SupportedExtensions.Contains(Path.GetExtension(segments[1]))) return false;
        var candidate = Path.GetFullPath(Path.Combine(_filesRoot, segments[0], segments[1]));
        var prefix = _filesRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!candidate.StartsWith(prefix, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            return false;
        fullPath = candidate;
        return true;
    }
}

public sealed record ImageMigrationInventory(int TotalFiles, long TotalBytes, int MissingFiles, IReadOnlyList<ImageMigrationFile> Files);
public sealed record ImageMigrationFile(string Path, long SizeBytes, int ReferenceCount, int ResponsiveVariantCount);
public sealed record ImageMigrationItemResult(string Path, string Status, long OriginalBytes, long WebpBytes, string? Message);
public sealed record ResponsiveImageVariantPayload(int Width, string ImageBase64);
