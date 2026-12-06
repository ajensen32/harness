using System.Text;

namespace Harness.Application.Delivery;

public static class ChatFiles
{
    public static bool Valid(ChatFile[]? files)
    {
        if (files == null) return true;
        if (files.Length > 4) return false;
        var total = 0;
        foreach (var file in files)
        {
            if (file == null || string.IsNullOrWhiteSpace(file.Name) || file.Name.Length > 160 ||
                file.Name.IndexOfAny(['/', '\\', '\r', '\n']) >= 0 || file.Data is not { Length: > 0 and <= 7000000 }) return false;
            try
            {
                var bytes = Convert.FromBase64String(file.Data);
                if ((total += bytes.Length) > 5 * 1024 * 1024 || bytes.Length == 0) return false;
                if (!(file.Mime switch
                {
                    "image/png" => bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}),
                    "image/jpeg" => bytes.AsSpan().StartsWith(new byte[] {255,216,255}),
                    "image/webp" => bytes.AsSpan().StartsWith("RIFF"u8) && bytes.Length > 12 && bytes.AsSpan(8).StartsWith("WEBP"u8),
                    "text/plain" => !bytes.Contains((byte)0) && new UTF8Encoding(false, true).GetCharCount(bytes) <= 100000,
                    _ => false
                })) return false;
            }
            catch (Exception e) when (e is FormatException or DecoderFallbackException) { return false; }
        }
        return true;
    }
}
