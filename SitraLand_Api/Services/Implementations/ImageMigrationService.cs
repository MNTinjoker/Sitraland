using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SitraLand_Api.Data;

namespace SitraLand_Api.Services.Implementations;

public sealed class ImageMigrationService
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png" };
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
        { "Products", "Site" };
    private const long MaxSourceBytes = 20 * 1024 * 1024;
    private const long MaxPixels = 40_000_000;

    private readonly DatabaseContext _db;
    private readonly string _filesRoot;

    public ImageMigrationService(DatabaseContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _filesRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "Files"));
    }

    public async Task<ImageMigrationInventory> GetInventoryAsync(CancellationToken cancellationToken)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var productPaths = await _db.Products.AsNoTracking()
            .Where(x => x.ImageFolderPath != null)
            .Select(x => x.ImageFolderPath!)
            .ToListAsync(cancellationToken);
        paths.UnionWith(productPaths);

        var galleryPaths = await _db.ProductGallerys.AsNoTracking()
            .Select(x => x.ImageFolderPath)
            .ToListAsync(cancellationToken);
        foreach (var gallery in galleryPaths)
            if (gallery != null) paths.UnionWith(gallery);

        var categoryPaths = await _db.Categories.AsNoTracking()
            .Where(x => x.ImagePath != null)
            .Select(x => x.ImagePath!)
            .ToListAsync(cancellationToken);
        paths.UnionWith(categoryPaths);

        var settingPaths = await _db.SiteSettings.AsNoTracking()
            .Where(x => x.Value != null)
            .Select(x => x.Value!)
            .ToListAsync(cancellationToken);
        paths.UnionWith(settingPaths);

        var files = new List<ImageMigrationFile>();
        var missing = 0;
        foreach (var path in paths)
        {
            if (!TryResolveSource(path, out var fullPath)) continue;
            if (!File.Exists(fullPath))
            {
                missing++;
                continue;
            }

            var info = new FileInfo(fullPath);
            files.Add(new ImageMigrationFile(path, info.Length, CountReferences(path)));
        }

        return new ImageMigrationInventory(
            files.Count,
            files.Sum(x => x.SizeBytes),
            missing,
            files.OrderByDescending(x => x.SizeBytes).ToArray());
    }

    public async Task<IReadOnlyList<ImageMigrationItemResult>> ProcessBatchAsync(
        IReadOnlyCollection<string> paths, CancellationToken cancellationToken)
    {
        if (paths.Count is < 1 or > 10)
            throw new InvalidOperationException("هر بار باید بین ۱ تا ۱۰ تصویر ارسال شود.");

        var results = new List<ImageMigrationItemResult>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                results.Add(await ProcessOneAsync(path, cancellationToken));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                results.Add(new ImageMigrationItemResult(path, "failed", 0, 0, ex.Message));
            }
        }
        return results;
    }

    private async Task<ImageMigrationItemResult> ProcessOneAsync(string path, CancellationToken cancellationToken)
    {
        if (!TryResolveSource(path, out var sourcePath))
            return new(path, "skipped", 0, 0, "مسیر خارج از پوشه‌های مجاز یا فرمت پشتیبانی‌نشده است.");

        if (!File.Exists(sourcePath))
            return new(path, "missing", 0, 0, "فایل اصلی پیدا نشد.");

        var originalBytes = new FileInfo(sourcePath).Length;
        if (originalBytes <= 0 || originalBytes > MaxSourceBytes)
            return new(path, "skipped", originalBytes, 0, "حجم فایل خارج از محدوده مجاز است.");

        var referenceCount = await CountReferencesAsync(path, cancellationToken);
        if (referenceCount == 0)
            return new(path, "skipped", originalBytes, 0, "این فایل دیگر در داده‌های فعلی استفاده نمی‌شود.");

        var webpPath = Path.ChangeExtension(sourcePath, ".webp");
        var relativeWebpPath = Path.ChangeExtension(path, ".webp").Replace('\\', '/');
        var tempPath = webpPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        long webpBytes;

        try
        {
            if (File.Exists(webpPath))
            {
                await ValidateImageAsync(webpPath, cancellationToken);
                webpBytes = new FileInfo(webpPath).Length;
            }
            else
            {
                await using var source = File.OpenRead(sourcePath);
                var identify = await Image.IdentifyAsync(source, cancellationToken);
                if (identify == null || identify.Width <= 0 || identify.Height <= 0 ||
                    (long)identify.Width * identify.Height > MaxPixels)
                    return new(path, "skipped", originalBytes, 0, "ابعاد تصویر نامعتبر یا بیش از حد مجاز است.");

                source.Position = 0;
                using var image = await Image.LoadAsync(source, cancellationToken);
                await using (var output = File.Create(tempPath))
                {
                    await image.SaveAsync(output, new WebpEncoder { Quality = 82 }, cancellationToken);
                }
                await ValidateImageAsync(tempPath, cancellationToken);
                webpBytes = new FileInfo(tempPath).Length;
                if (webpBytes >= originalBytes)
                    return new(path, "no-savings", originalBytes, webpBytes, "نسخه WebP کوچک‌تر نشد؛ فایل اصلی حفظ شد.");

                File.Move(tempPath, webpPath, overwrite: false);
            }

            if (webpBytes >= originalBytes)
                return new(path, "no-savings", originalBytes, webpBytes, "نسخه WebP موجود کوچک‌تر نیست؛ فایل اصلی حفظ شد.");

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            var products = await _db.Products.Where(x => x.ImageFolderPath == path).ToListAsync(cancellationToken);
            foreach (var product in products) product.ImageFolderPath = relativeWebpPath;

            var galleries = await _db.ProductGallerys.ToListAsync(cancellationToken);
            foreach (var gallery in galleries)
            {
                if (gallery.ImageFolderPath == null) continue;
                var changed = false;
                for (var i = 0; i < gallery.ImageFolderPath.Count; i++)
                {
                    if (string.Equals(gallery.ImageFolderPath[i], path, StringComparison.OrdinalIgnoreCase))
                    {
                        gallery.ImageFolderPath[i] = relativeWebpPath;
                        changed = true;
                    }
                }
                if (changed) _db.Entry(gallery).Property(x => x.ImageFolderPath).IsModified = true;
            }

            var categories = await _db.Categories.Where(x => x.ImagePath == path).ToListAsync(cancellationToken);
            foreach (var category in categories) category.ImagePath = relativeWebpPath;

            var settings = await _db.SiteSettings.Where(x => x.Value == path).ToListAsync(cancellationToken);
            foreach (var setting in settings) setting.Value = relativeWebpPath;

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new(path, "converted", originalBytes, webpBytes, null);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    private int CountReferences(string path)
    {
        // Used only for inventory display; exact reference counts are rechecked before writes.
        var count = _db.Products.AsNoTracking().Count(x => x.ImageFolderPath == path);
        count += _db.Categories.AsNoTracking().Count(x => x.ImagePath == path);
        count += _db.SiteSettings.AsNoTracking().Count(x => x.Value == path);
        var galleries = _db.ProductGallerys.AsNoTracking().Select(x => x.ImageFolderPath).ToList();
        count += galleries.Sum(x => x?.Count(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) ?? 0);
        return count;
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

    private bool TryResolveSource(string relativePath, out string fullPath)
    {
        fullPath = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath)) return false;
        var normalized = relativePath.Replace('\\', '/');
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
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

    private static async Task ValidateImageAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var info = await Image.IdentifyAsync(stream, cancellationToken);
        if (info == null || info.Width <= 0 || info.Height <= 0 ||
            (long)info.Width * info.Height > MaxPixels)
            throw new InvalidOperationException("فایل خروجی تصویر معتبر نیست.");
        stream.Position = 0;
        using var image = await Image.LoadAsync(stream, cancellationToken);
    }
}

public sealed record ImageMigrationInventory(int TotalFiles, long TotalBytes, int MissingFiles, IReadOnlyList<ImageMigrationFile> Files);
public sealed record ImageMigrationFile(string Path, long SizeBytes, int ReferenceCount);
public sealed record ImageMigrationItemResult(string Path, string Status, long OriginalBytes, long WebpBytes, string? Message);
