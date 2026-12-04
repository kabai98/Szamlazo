using Szamlazo.Domain.Enums;

namespace Szamlazo.Infrastructure.Documents;

internal static class OriginalFilePolicy
{
    public static (string Name, string Extension, string ContentType, ExpenseSource Source) Inspect(string filename, ReadOnlySpan<byte> bytes)
    {
        var name = Path.GetFileName(filename.Replace('\\', '/')).Trim();
        if (name.Length is < 1 or > 255 || name.Any(char.IsControl)) throw new InvalidDataException("Érvénytelen fájlnév.");
        var extension = Path.GetExtension(name).ToLowerInvariant();
        var valid = extension switch
        {
            ".jpg" or ".jpeg" or ".jfif" => bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff }),
            ".png" => bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WEBP"u8),
            ".tif" or ".tiff" => bytes.StartsWith("II*\0"u8) || bytes.StartsWith("MM\0*"u8) || bytes.StartsWith("II+\0"u8) || bytes.StartsWith("MM\0+"u8),
            ".pdf" => bytes.StartsWith("%PDF-"u8),
            ".xlsx" => bytes.StartsWith(new byte[] { 0x50, 0x4b, 0x03, 0x04 }),
            ".xls" => bytes.StartsWith(new byte[] { 0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1 }) ||
                bytes.Length >= 4 && bytes[0] == 0x09 && bytes[1] is 0x00 or 0x02 or 0x04 or 0x08,
            ".csv" => bytes.Length > 0 && (bytes.StartsWith(new byte[] { 0xff, 0xfe }) || bytes.StartsWith(new byte[] { 0xfe, 0xff }) ||
                !bytes[..Math.Min(bytes.Length, 8192)].Contains((byte)0)),
            _ => false
        };
        if (!valid) throw new InvalidDataException("A fájl tartalma nem egyezik egy támogatott kép, PDF vagy táblázat formátumával.");
        var contentType = extension switch
        {
            ".pdf" => "application/pdf", ".csv" => "text/csv", ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".png" => "image/png", ".webp" => "image/webp", ".tif" or ".tiff" => "image/tiff", _ => "image/jpeg"
        };
        var source = extension == ".pdf" ? ExpenseSource.Pdf : extension is ".csv" or ".xls" or ".xlsx" ? ExpenseSource.Spreadsheet : ExpenseSource.Image;
        return (name, extension, contentType, source);
    }
    public static bool IsAllowedExtension(string extension) => extension is ".jpg" or ".jpeg" or ".jfif" or ".png" or ".webp" or ".tif" or ".tiff" or ".pdf" or ".xls" or ".xlsx" or ".csv";
}
