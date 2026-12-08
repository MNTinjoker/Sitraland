using Microsoft.EntityFrameworkCore;
using SitraLand_Api.Data;
using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Services.Implementations;

public sealed class ImageMigrationCoordinator
{
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
        { "Products", "Site" };
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png" };

    private readonly DatabaseContext _db;
    private readonly ImageMigrationService _processor;
    private readonly string _filesRoot;

    public ImageMigrationCoordinator(DatabaseContext db, ImageMigrationService processor, IWebHostEnvironment environment)
    {
        _db = db;
        _processor = processor;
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
            {
                if (!string.IsNullOrWhiteSpace(path))
                    counts[path] = counts.GetValueOrDefault(path) + 1;
            }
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
            files.Add(new ImageMigrationFile(pair.Key, new FileInfo(fullPath).Length, pair.Value));
        }

        return new ImageMigrationInventory(files.Count, files.Sum(x => x.SizeBytes), missing,
            files.OrderByDescending(x => x.SizeBytes).ToArray());
    }

    public Task<IReadOnlyList<ImageMigrationItemResult>> ProcessBatchAsync(
        IReadOnlyCollection<string> paths, CancellationToken cancellationToken) =>
        _processor.ProcessBatchAsync(paths, cancellationToken);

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
