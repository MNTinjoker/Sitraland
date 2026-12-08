namespace SitraLand_Api.Services.Interfaces;

public interface IImageVariantService
{
    Task<ImageVariantFile?> GetVariantAsync(
        string folder,
        string fileName,
        int requestedWidth,
        CancellationToken cancellationToken);
}

public sealed record ImageVariantFile(string PhysicalPath, string ContentType, bool IsGeneratedVariant);
