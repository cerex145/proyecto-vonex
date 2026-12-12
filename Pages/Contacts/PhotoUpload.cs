using HncContacts.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SkiaSharp;

namespace HncContacts.Pages.Contacts;

internal static class PhotoUpload
{
    internal const int MaximumBytes = 5 * 1024 * 1024;
    internal const int MaximumRequestBytes = MaximumBytes + 1024 * 1024;
    private const int MaximumDimension = 2048;
    private const string Field = "Input.Photo";
    private const string FormatError = "Selecciona una foto JPEG o PNG válida y completa.";

    internal static async Task<ContactPhoto?> ReadAsync(
        IFormFile? file, bool required, ModelStateDictionary modelState, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            if (required)
            {
                modelState.AddModelError(Field, "Agrega una foto JPEG o PNG.");
            }
            return null;
        }

        if (file.Length is <= 0 or > MaximumBytes)
        {
            modelState.AddModelError(Field, "La foto debe tener contenido y pesar hasta 5 MiB.");
            return null;
        }

        var bytes = new byte[(int)file.Length];
        try
        {
            await using var input = file.OpenReadStream();
            await input.ReadExactlyAsync(bytes, cancellationToken);
        }
        catch (IOException)
        {
            modelState.AddModelError(Field, FormatError);
            return null;
        }

        var format = GetCompleteFormat(bytes);
        if (format is null)
        {
            modelState.AddModelError(Field, FormatError);
            return null;
        }

        using var stream = new SKMemoryStream(bytes);
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat != format)
        {
            modelState.AddModelError(Field, FormatError);
            return null;
        }
        var info = codec.Info;
        if (info.Width is <= 0 or > MaximumDimension || info.Height is <= 0 or > MaximumDimension)
        {
            modelState.AddModelError(Field, "La foto debe medir hasta 2048 × 2048 píxeles.");
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var pixels = new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888,
            info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul);
        using var bitmap = new SKBitmap(pixels);
        if (codec.GetPixels(pixels, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            modelState.AddModelError(Field, FormatError);
            return null;
        }

        using var oriented = Orient(bitmap, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(oriented ?? bitmap);
        using var encoded = image.Encode(format.Value, 90);
        if (encoded is null || encoded.Size > MaximumBytes)
        {
            modelState.AddModelError(Field, "Usa una foto que quede dentro de 5 MiB después del procesamiento.");
            return null;
        }

        return new ContactPhoto
        {
            Content = encoded.ToArray(),
            ContentType = format == SKEncodedImageFormat.Jpeg ? "image/jpeg" : "image/png",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static SKEncodedImageFormat? GetCompleteFormat(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) && bytes.EndsWith(new byte[] { 0xFF, 0xD9 }))
        {
            return SKEncodedImageFormat.Jpeg;
        }
        if (bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
            && bytes.EndsWith(new byte[] { 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 }))
        {
            return SKEncodedImageFormat.Png;
        }
        return null;
    }

    private static SKBitmap? Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin == SKEncodedOrigin.TopLeft)
        {
            return null;
        }

        var width = source.Width;
        var height = source.Height;
        // Coordinates map the encoded raster to its displayed orientation.
        var transform = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
            _ => SKMatrix.Identity
        };
        var swapsAxes = origin >= SKEncodedOrigin.LeftTop;
        var output = new SKBitmap(swapsAxes ? height : width, swapsAxes ? width : height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(output);
        canvas.SetMatrix(transform);
        canvas.DrawBitmap(source, 0, 0);
        return output;
    }
}
