using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Tests;

internal sealed class FakeImageService : IImageService
{
    public List<string> SavedPaths { get; } = new();
    public List<string> DeletedPaths { get; } = new();

    public string SaveBase64(string bs64, string TargetFolder, string FileType, int type)
    {
        var path = TargetFolder + "/fake" + FileType;
        SavedPaths.Add(path);
        return path;
    }

    public void TryDelete(string? relativePath)
    {
        if (!string.IsNullOrWhiteSpace(relativePath)) DeletedPaths.Add(relativePath);
    }

    public string SaveBase64WithOutType(string bs64, string TargetFolder, int type)
    {
        return TargetFolder + "/fake";
    }
}
