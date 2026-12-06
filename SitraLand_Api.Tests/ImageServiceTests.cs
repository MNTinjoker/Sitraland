using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class ImageServiceTests
{
    private readonly ImageService _service = new();

    [Fact]
    public void SaveBase64_RejectsContentWithoutSupportedImageSignature()
    {
        var invalidImage = Convert.ToBase64String("not an image"u8.ToArray());

        var exception = Assert.Throws<InvalidOperationException>(() =>
            _service.SaveBase64(invalidImage, "Products", ".png", 2));

        Assert.Contains("Unsupported or invalid image content", exception.Message);
    }

    [Fact]
    public void SaveBase64_RejectsMismatchBetweenExtensionAndImageSignature()
    {
        byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        var encoded = Convert.ToBase64String(pngSignature);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            _service.SaveBase64(encoded, "Products", ".jpg", 2));

        Assert.Contains("does not match", exception.Message);
    }

    [Fact]
    public void SaveBase64_RejectsMalformedBase64()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _service.SaveBase64("%%%not-base64%%%", "Products", ".png", 2));

        Assert.Contains("not valid Base64", exception.Message);
    }

    [Fact]
    public void SaveBase64WithOutType_RejectsOversizedPayloadBeforeDecoding()
    {
        var oversizedBase64 = new string('A', 14 * 1024 * 1024 + 8);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            _service.SaveBase64WithOutType(oversizedBase64, "Products", 2));

        Assert.Contains("maximum allowed size", exception.Message);
    }
    [Fact]
    public void TryDelete_RemovesFileInsideFilesDirectory()
    {
        var relativePath = Path.Combine("Products", $"cleanup-{Guid.NewGuid():N}.png");
        var fullPath = Path.Combine("Files", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllBytes(fullPath, new byte[] { 1, 2, 3 });

        try
        {
            _service.TryDelete(relativePath);
            Assert.False(File.Exists(fullPath));
        }
        finally
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
    }

    [Fact]
    public void TryDelete_RefusesPathTraversalOutsideFilesDirectory()
    {
        var fileName = $"sitraland-outside-{Guid.NewGuid():N}.txt";
        File.WriteAllText(fileName, "must remain");
        try
        {
            _service.TryDelete(Path.Combine("..", fileName));
            Assert.True(File.Exists(fileName));
        }
        finally
        {
            if (File.Exists(fileName)) File.Delete(fileName);
        }
    }

}
