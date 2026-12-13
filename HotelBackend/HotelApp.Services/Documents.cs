using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using HotelApp.Core;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using QRCoder;
using QuestPDF.Fluent;
namespace HotelApp.Services;

public class QrService : IQrService
{
    public byte[] Generer(string contenu)
    {
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}
// Au démarrage : QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
public class PdfService(IQrService qr) : IPdfService
{
    public byte[] Bon(Reservation r, Client c) => Document.Create(d => d.Page(p =>
    {
        p.Margin(40);
        p.Header().Text("Bon de réservation").FontSize(22).Bold();
        p.Content().PaddingTop(20).Column(col =>
        {
            col.Item().Text($"Réservation n° {r.Id}");
            col.Item().Text($"Client : {c}");
            col.Item().Text($"Du {r.DateArrivee:dd/MM/yyyy} au {r.DateDepart:dd/MM/yyyy}");
            col.Item().Text($"Personnes : {r.NbPersonnes}");
            col.Item().Text($"Total : {r.MontantTotal:N2} DH");
            col.Item().PaddingTop(20).Width(120).Image(qr.Generer(r.CodeQR));
        });
    })).GeneratePdf();
}
public record SmtpConfig(string Host, int Port, string User, string Password, string From);
public class EmailService(SmtpConfig cfg) : IEmailService
{
    public async Task EnvoyerAsync(string to, string sujet, string corps, byte[]? pdf = null)
    {
        var msg = new MimeMessage();
        msg.From.Add(MailboxAddress.Parse(cfg.From));
        msg.To.Add(MailboxAddress.Parse(to));
        msg.Subject = sujet;
        var body = new BodyBuilder { TextBody = corps };
        if (pdf != null) body.Attachments.Add("bon-reservation.pdf", pdf);
        msg.Body = body.ToMessageBody();
        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(cfg.Host, cfg.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(cfg.User, cfg.Password);
        await smtp.SendAsync(new MailKit.SendRequest(msg));
        await smtp.DisconnectAsync(true);
    }
}
public class ExportService<T>(IEnumerable<T> data) : IExportable
{
    public byte[] ExportToExcel()
    {
        using var wb = new XLWorkbook();
        wb.AddWorksheet("Export").Cell(1, 1).InsertTable(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
    public byte[] ExportToCsv()
    {
        using var sw = new StringWriter();
        using var csv = new CsvWriter(sw, CultureInfo.InvariantCulture);
        csv.WriteRecords(data);
        csv.Flush();
        return Encoding.UTF8.GetBytes(sw.ToString());
    }
}
// Attention : ne pas exporter PasswordHash (projeter les clients avant l'export).
