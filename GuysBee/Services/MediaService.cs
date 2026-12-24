using System.Security.Cryptography;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace GuysBee.Services;

public static class MediaUrls
{
    public static readonly int[] Widths = [480, 800, 1200];

    public static string Src(MediaAsset m, int width = 800) => $"/media/{m.BaseName}-{width}.webp";

    public static string Src(string baseName, int width = 800) => $"/media/{baseName}-{width}.webp";

    public static string SrcSet(string baseName) =>
        string.Join(", ", Widths.Select(w => $"{Src(baseName, w)} {w}w"));

    public static string SrcSet(MediaAsset m) =>
        string.Join(", ", Widths.Select(w => $"{Src(m, w)} {w}w"));

    public static string Alt(MediaAsset m) =>
        !string.IsNullOrWhiteSpace(m.AltText) ? m.AltText!
        : !string.IsNullOrWhiteSpace(m.Caption) ? m.Caption!
        : "Photo de GUY's Bee";
}

public record ImportResult(int Imported, int Duplicates, int Errors);

/// <summary>Import et optimisation des images : WebP en 480/800/1200 px, dédoublonnage par empreinte.</summary>
public class MediaService
{
    private static readonly string[] Extensions = [".webp", ".jpg", ".jpeg", ".png"];
    private const long MaxPixels = 100_000_000;

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly ILogger<MediaService> _logger;

    public MediaService(AppDbContext db, IWebHostEnvironment env, IConfiguration config, ILogger<MediaService> logger)
    {
        _db = db;
        _env = env;
        _config = config;
        _logger = logger;
    }

    private string OutputDir => Path.Combine(_env.WebRootPath, "media");

    public string SourceFolder =>
        _config["Media:SourceFolder"] is { Length: > 0 } custom
            ? custom
            : Path.Combine(_env.ContentRootPath, "posts");

    public async Task<ImportResult> ImportFolderAsync(int? maxWidth = null, CancellationToken ct = default)
    {
        if (!Directory.Exists(SourceFolder)) return new ImportResult(0, 0, 0);

        int imported = 0, dups = 0, errors = 0;
        var files = Directory.GetFiles(SourceFolder)
            .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            try
            {
                var bytes = await File.ReadAllBytesAsync(file, ct);
                var asset = await AddAsync(bytes, Path.GetFileName(file), maxWidth, ct);
                if (asset is null) dups++; else imported++;
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogWarning(ex, "Import impossible pour {File}", file);
            }
        }
        return new ImportResult(imported, dups, errors);
    }

    public async Task<string?> SavePhotoAsync(IFormFile file, CancellationToken ct = default)
    {
        if (!Extensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            throw new InvalidOperationException("Format non accepté (WebP, JPG ou PNG).");
        if (file.Length > 15 * 1024 * 1024)
            throw new InvalidOperationException("Fichier trop volumineux (15 Mo maximum).");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var existing = await _db.MediaAssets.FirstOrDefaultAsync(m => m.ContentHash == hash, ct);
        if (existing is not null) return existing.BaseName;
        return (await AddAsync(bytes, Path.GetFileName(file.FileName), null, ct))?.BaseName;
    }

    public async Task<MediaAsset?> AddUploadAsync(IFormFile file, int? maxWidth = null, CancellationToken ct = default)
    {
        if (!Extensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            throw new InvalidOperationException("Format non accepté (WebP, JPG ou PNG).");
        if (file.Length > 15 * 1024 * 1024)
            throw new InvalidOperationException("Fichier trop volumineux (15 Mo maximum).");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        return await AddAsync(ms.ToArray(), Path.GetFileName(file.FileName), maxWidth, ct);
    }

    /// <summary>Retourne null si l'image existe déjà (même contenu).</summary>
    private async Task<MediaAsset?> AddAsync(byte[] bytes, string sourceName, int? maxWidth, CancellationToken ct)
    {
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (await _db.MediaAssets.AnyAsync(m => m.ContentHash == hash, ct)) return null;

        using var image = Decode(bytes);
        if (maxWidth is > 0 && image.Width > maxWidth)
            image.Swap(Resize(image.Bitmap, maxWidth.Value));
        var width = image.Width;
        var height = image.Height;

        var baseName = "m-" + hash[..12];
        Directory.CreateDirectory(OutputDir);

        foreach (var w in MediaUrls.Widths)
        {
            using var resized = Resize(image.Bitmap, Math.Min(w, width));
            using var picture = SKImage.FromBitmap(resized);
            using var webp = picture.Encode(SKEncodedImageFormat.Webp, 80)
                ?? throw new InvalidOperationException("La photo n'a pas pu être enregistrée.");
            await File.WriteAllBytesAsync(Path.Combine(OutputDir, $"{baseName}-{w}.webp"), webp.ToArray(), ct);
        }

        if (await _db.MediaAssets.AnyAsync(m => m.SourceFileName == sourceName, ct))
            sourceName = $"{hash[..8]}-{sourceName}";

        var asset = new MediaAsset
        {
            SourceFileName = sourceName,
            BaseName = baseName,
            ContentHash = hash,
            Kind = MediaKind.Image,
            Status = MediaStatus.Draft,
            Width = width,
            Height = height,
            SortOrder = (await _db.MediaAssets.MaxAsync(m => (int?)m.SortOrder, ct) ?? 0) + 1
        };
        _db.MediaAssets.Add(asset);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            DeleteFiles(baseName);
            throw;
        }
        return asset;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var asset = await _db.MediaAssets.FindAsync([id], ct);
        if (asset is null) return;

        _db.MediaAssets.Remove(asset);
        await _db.SaveChangesAsync(ct);
        DeleteFiles(asset.BaseName);
    }

    private void DeleteFiles(string baseName)
    {
        foreach (var w in MediaUrls.Widths)
        {
            var path = Path.Combine(OutputDir, $"{baseName}-{w}.webp");
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private sealed class Picture(SKBitmap bitmap) : IDisposable
    {
        public SKBitmap Bitmap { get; private set; } = bitmap;
        public int Width => Bitmap.Width;
        public int Height => Bitmap.Height;
        public void Swap(SKBitmap other) { Bitmap.Dispose(); Bitmap = other; }
        public void Dispose() => Bitmap.Dispose();
    }

    /// <summary>
    /// Décode en sRGB et remet la photo à l'endroit. Les métadonnées (dont la position GPS) ne sont pas recopiées.
    /// </summary>
    private static Picture Decode(byte[] bytes)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data) ?? throw new UnreadableImageException();
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels) throw new UnreadableImageException();

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul, SKColorSpace.CreateSrgb());
        var bitmap = SKBitmap.Decode(codec, info) ?? throw new UnreadableImageException();
        var picture = new Picture(bitmap);
        if (codec.EncodedOrigin != SKEncodedOrigin.TopLeft) picture.Swap(Orient(bitmap, codec.EncodedOrigin));
        return picture;
    }

    private static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        var rotated = origin >= SKEncodedOrigin.LeftTop;
        int w = rotated ? source.Height : source.Width, h = rotated ? source.Width : source.Height;
        var result = new SKBitmap(source.Info.WithSize(w, h));
        using var canvas = new SKCanvas(result);
        canvas.SetMatrix(origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, w, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, w, -1, 0, h, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, h, 0, 0, 1),
            _ => SKMatrix.Identity
        });
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        return result;
    }

    private static SKBitmap Resize(SKBitmap source, int width)
    {
        var height = Math.Max(1, (int)Math.Round(source.Height * (double)width / source.Width));
        return source.Resize(source.Info.WithSize(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            ?? throw new UnreadableImageException();
    }
}

public class UnreadableImageException : Exception
{
    public UnreadableImageException() : base("Image illisible. Utilisez une photo JPG, PNG ou WebP.") { }
}
