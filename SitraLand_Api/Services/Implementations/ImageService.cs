using SitraLand_Api.Services.Interfaces;

namespace SitraLand_Api.Services.Implementations
{
    public class ImageService : IImageService, IDisposable
    {
        private const int MaxImageBytes = 10 * 1024 * 1024;
        private static readonly IReadOnlyDictionary<string, Func<byte[], bool>> ImageSignatures =
            new Dictionary<string, Func<byte[], bool>>(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = bytes => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
                [".jpeg"] = bytes => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
                [".png"] = bytes => bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                [".webp"] = bytes => bytes.Length >= 12 &&
                    bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                    bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),
                [".ico"] = bytes => bytes.Length >= 6 &&
                    bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0x01 && bytes[3] == 0x00
            };

        public void Dispose() { }

        public void TryDelete(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            try
            {
                if (Path.IsPathRooted(relativePath) ||
                    relativePath.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                        .Any(segment => segment is "." or ".."))
                {
                    return;
                }

                var filesRoot = Path.GetFullPath("Files");
                var fullPath = Path.GetFullPath(Path.Combine(filesRoot, relativePath));
                var rootPrefix = filesRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                var comparison = OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;

                if (fullPath.StartsWith(rootPrefix, comparison) && File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch
            {
                // Cleanup is best-effort and must never mask the original save failure.
            }
        }

        public string SaveBase64(string bs64, string TargetFolder, string FileType, int type)
        {
            return Save(bs64, TargetFolder, FileType, type);
        }

        public string SaveBase64WithOutType(string bs64, string TargetFolder, int type)
        {
            return Save(bs64, TargetFolder, null, type);
        }

        private static string Save(string encodedContent, string targetFolder, string? fileType, int type)
        {
            if (string.IsNullOrWhiteSpace(encodedContent))
            {
                throw new InvalidOperationException("Image content is required.");
            }

            var base64 = encodedContent;
            var commaIndex = encodedContent.IndexOf(',');
            if (commaIndex >= 0)
            {
                base64 = encodedContent[(commaIndex + 1)..];
            }

            // Reject oversized input before allocating the decoded byte array.
            var maxEncodedLength = ((MaxImageBytes + 2L) / 3L) * 4L;
            if (base64.Length == 0 || base64.Length > maxEncodedLength)
            {
                throw new InvalidOperationException("Image exceeds the maximum allowed size of 10 MB.");
            }

            byte[] contents;
            try
            {
                contents = Convert.FromBase64String(base64);
            }
            catch (FormatException)
            {
                throw new InvalidOperationException("Image content is not valid Base64.");
            }

            if (contents.Length == 0 || contents.Length > MaxImageBytes)
            {
                throw new InvalidOperationException("Image exceeds the maximum allowed size of 10 MB or is empty.");
            }

            var detectedType = ImageSignatures.FirstOrDefault(entry => entry.Value(contents)).Key;
            if (detectedType == null)
            {
                throw new InvalidOperationException("Unsupported or invalid image content. Use JPG, PNG, WEBP, or ICO.");
            }

            if (!string.IsNullOrWhiteSpace(fileType) &&
                !string.Equals(NormalizeExtension(fileType), detectedType, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The image content does not match the file extension.");
            }

            if (string.IsNullOrWhiteSpace(targetFolder) ||
                targetFolder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                targetFolder.Contains('/') || targetFolder.Contains('\\') ||
                targetFolder is "." or "..")
            {
                throw new InvalidOperationException("Invalid image destination.");
            }

            var name = Guid.NewGuid().ToString("N");
            var relativeLocation = targetFolder + "/" + name + detectedType;
            var fullLocation = type == 1
                ? Path.Combine(targetFolder, name + detectedType)
                : Path.Combine("Files", targetFolder, name + detectedType);

            var directory = Path.GetDirectoryName(fullLocation);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(fullLocation, contents);
            return relativeLocation;
        }

        private static string NormalizeExtension(string extension)
        {
            var normalized = extension.Trim();
            return normalized.StartsWith('.') ? normalized.ToLowerInvariant() : "." + normalized.ToLowerInvariant();
        }
    }
}
