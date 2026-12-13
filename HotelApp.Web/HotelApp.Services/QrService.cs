using HotelApp.Core.Interfaces;
using QRCoder;

namespace HotelApp.Services;

/// <summary>
/// Service de génération de QR Code (Section 3.3 du rapport).
/// </summary>
public sealed class QrService : IQrService
{
    public byte[] GenererQr(string contenu)
    {
        using var gen = new QRCodeGenerator();
        var data = gen.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}
