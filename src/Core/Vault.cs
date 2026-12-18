using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Driftwood;

/// <summary>
/// Saves are sealed: compressed, encrypted, and useless after any change by hand. The key ships inside the game, so this
/// stops curious players with a text editor, not somebody who takes the program apart.
/// </summary>
public static class Vault
{
    static readonly byte[] Magic = "DISV1"u8.ToArray();
    static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("~", "salt", "tide", 1907 * 11, "driftwood", "isles")));

    public static byte[] Pack(string text)
    {
        using var m = new MemoryStream();
        using (var z = new GZipStream(m, CompressionLevel.Optimal)) z.Write(Encoding.UTF8.GetBytes(text));
        return m.ToArray();
    }

    public static string Unpack(byte[] data)
    {
        using var z = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
        using var m = new MemoryStream();
        var buf = new byte[16384];
        for (int n; (n = z.Read(buf)) > 0;) { m.Write(buf, 0, n); if (m.Length > 32 << 20) throw new InvalidDataException(); }
        return Encoding.UTF8.GetString(m.GetBuffer(), 0, (int)m.Length);
    }

    public static byte[] Seal(string text)
    {
        var plain = Pack(text);
        var nonce = RandomNumberGenerator.GetBytes(12);
        byte[] tag = new byte[16], secret = new byte[plain.Length];
        using var aes = new AesGcm(Key, 16);
        aes.Encrypt(nonce, plain, secret, tag, Magic);
        return [.. Magic, .. nonce, .. tag, .. secret];
    }

    public static string Open(byte[] file)
    {
        if (file.Length < 33 || !file.AsSpan(0, 5).SequenceEqual(Magic)) throw new InvalidDataException("not a sealed file");
        var plain = new byte[file.Length - 33];
        using var aes = new AesGcm(Key, 16);
        aes.Decrypt(file.AsSpan(5, 12), file.AsSpan(33), file.AsSpan(17, 16), plain, Magic);
        return Unpack(plain);
    }

    /// <summary>Writes the new file next to the old one first, so a crash can't leave half a save.</summary>
    public static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp = path + ".tmp";
        File.WriteAllBytes(tmp, Seal(text));
        File.Move(tmp, path, true);
    }
}
