using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Bhara.Printing;

/// <summary>
/// Loads document images for thumbnails and printing. Photos from phones are turned upright,
/// and PDF pages are rendered with the PDF engine built into Windows (no extra library).
/// Files are read fully into memory, so they are never left locked.
/// </summary>
public static class ImageLoader
{
    public static Task<ImageSource> ThumbnailAsync(string path, int width) =>
        IsPdf(path) ? RenderPdfPageAsync(path, 0, width) : Task.Run(() => LoadImage(path, width));

    /// <summary>A full-size image, or the first page of a PDF (used for the NID page of the contract).</summary>
    public static Task<ImageSource> FirstPageAsync(string path) =>
        IsPdf(path) ? RenderPdfPageAsync(path, 0, 1400) : Task.Run(() => LoadImage(path, null));

    /// <summary>Every page of a PDF at print quality (200 DPI).</summary>
    public static async Task<IReadOnlyList<ImageSource>> PdfPagesAsync(string path)
    {
        var pdf = await OpenPdfAsync(path);
        var pages = new List<ImageSource>();
        for (uint i = 0; i < pdf.PageCount; i++)
        {
            using var page = pdf.GetPage(i);
            pages.Add(await RenderAsync(page, (uint)Math.Round(page.Size.Width * 200 / 96)));
        }
        return pages;
    }

    public static ImageSource LoadImage(string path, int? decodeWidth)
    {
        var bytes = File.ReadAllBytes(path);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        if (decodeWidth is { } w) bmp.DecodePixelWidth = w;
        bmp.StreamSource = new MemoryStream(bytes);
        bmp.EndInit();
        bmp.Freeze();
        return Upright(bytes, bmp);
    }

    /// <summary>Applies the EXIF orientation that phone cameras write, so NID photos aren't sideways.</summary>
    private static BitmapSource Upright(byte[] bytes, BitmapSource image)
    {
        try
        {
            var frame = BitmapFrame.Create(new MemoryStream(bytes), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (frame.Metadata is BitmapMetadata md && md.ContainsQuery("System.Photo.Orientation") &&
                md.GetQuery("System.Photo.Orientation") is ushort orientation)
            {
                var angle = orientation switch { 3 => 180, 6 => 90, 8 => 270, _ => 0 };
                if (angle != 0)
                {
                    var rotated = new TransformedBitmap(image, new RotateTransform(angle));
                    rotated.Freeze();
                    return rotated;
                }
            }
        }
        catch
        {
            // No readable metadata (PNG, stripped JPEG): use as is.
        }
        return image;
    }

    private static bool IsPdf(string path) => path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private static async Task<PdfDocument> OpenPdfAsync(string path)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        return await PdfDocument.LoadFromFileAsync(file);
    }

    private static async Task<ImageSource> RenderPdfPageAsync(string path, uint index, int width)
    {
        var pdf = await OpenPdfAsync(path);
        using var page = pdf.GetPage(Math.Min(index, pdf.PageCount - 1));
        return await RenderAsync(page, (uint)width);
    }

    private static async Task<ImageSource> RenderAsync(PdfPage page, uint width)
    {
        using var stream = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(stream, new PdfPageRenderOptions { DestinationWidth = width });
        stream.Seek(0);
        var ms = new MemoryStream();
        await stream.AsStreamForRead().CopyToAsync(ms);
        ms.Position = 0;

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }
}
