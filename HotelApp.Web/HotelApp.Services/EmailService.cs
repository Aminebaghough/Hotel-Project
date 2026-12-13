using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Services.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HotelApp.Services;

/// <summary>
/// Service d'envoi d'e-mails asynchrone avec MailKit (Section 3.3 du rapport).
/// </summary>
public sealed class EmailService : IEmailService
{
    private readonly SmtpSettings _cfg;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<SmtpSettings> options, ILogger<EmailService> logger)
    {
        _cfg = options.Value;
        _logger = logger;
    }

    public async Task<bool> EnvoyerConfirmationAsync(string to, string nomClient, Reservation reservation, byte[] pdfBytes)
    {
        var sujet = $"Confirmation de votre réservation #{reservation.Id} - Hôtel Atlas Royal";
        var corps = $@"
            <div style='font-family: Arial, sans-serif; color: #222;'>
                <h2 style='color: #1B365D;'>Bonjour {System.Net.WebUtility.HtmlEncode(nomClient)},</h2>
                <p>Nous avons bien enregistré votre réservation à l'<strong>Hôtel Atlas Royal</strong>.</p>
                <ul>
                    <li><strong>Référence :</strong> #{reservation.Id} ({System.Net.WebUtility.HtmlEncode(reservation.CodeQR)})</li>
                    <li><strong>Type de chambre :</strong> {System.Net.WebUtility.HtmlEncode(reservation.TypeChambre?.Libelle ?? "Chambre")}</li>
                    <li><strong>Chambre attribuée :</strong> N° {System.Net.WebUtility.HtmlEncode(reservation.Chambre?.Numero ?? "-")}</li>
                    <li><strong>Du :</strong> {reservation.DateArrivee:dd/MM/yyyy} <strong>au :</strong> {reservation.DateDepart:dd/MM/yyyy}</li>
                    <li><strong>Montant total :</strong> {reservation.MontantTotal:N2} DH</li>
                    <li><strong>Statut :</strong> {System.Net.WebUtility.HtmlEncode(reservation.Statut)}</li>
                </ul>
                <p>Vous trouverez ci-joint votre bon de réservation officiel au format PDF contenant votre QR Code.</p>
                <p>À très bientôt,<br/><strong>L'équipe Hôtel Atlas Royal</strong></p>
            </div>";

        return await EnvoyerAsync(to, sujet, corps, pdfBytes);
    }

    public async Task<bool> EnvoyerAnnulationAsync(string to, string nomClient, Reservation reservation)
    {
        var sujet = $"Annulation de votre réservation #{reservation.Id} - Hôtel Atlas Royal";
        var corps = $@"
            <div style='font-family: Arial, sans-serif; color: #222;'>
                <h2 style='color: #1B365D;'>Bonjour {System.Net.WebUtility.HtmlEncode(nomClient)},</h2>
                <p>Votre réservation <strong>#{reservation.Id}</strong> (du {reservation.DateArrivee:dd/MM/yyyy} au {reservation.DateDepart:dd/MM/yyyy}) a bien été annulée.</p>
                <p>Nous espérons vous accueillir prochainement à l'Hôtel Atlas Royal.</p>
            </div>";

        return await EnvoyerAsync(to, sujet, corps, null);
    }

    private async Task<bool> EnvoyerAsync(string to, string sujet, string corps, byte[]? pdf)
    {
        if (!_cfg.Enabled || string.IsNullOrWhiteSpace(_cfg.Host))
        {
            _logger.LogInformation(
                "Envoi SMTP désactivé ou non configuré : e-mail '{Sujet}' pour {Destinataire} simulé/journalisé.",
                sujet, to);
            return false;
        }

        try
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_cfg.FromName, _cfg.From));
            msg.To.Add(MailboxAddress.Parse(to));
            msg.Subject = sujet;

            var builder = new BodyBuilder { HtmlBody = corps };
            if (pdf is not null && pdf.Length > 0)
            {
                builder.Attachments.Add("bon-reservation.pdf", pdf, ContentType.Parse("application/pdf"));
            }
            msg.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(_cfg.Host, _cfg.Port, SecureSocketOptions.StartTls);
            if (!string.IsNullOrWhiteSpace(_cfg.User))
            {
                await smtp.AuthenticateAsync(_cfg.User, _cfg.Password);
            }
            await smtp.SendAsync(new SendRequest(msg));
            await smtp.DisconnectAsync(true);

            _logger.LogInformation("E-mail '{Sujet}' envoyé avec succès à {Destinataire}.", sujet, to);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'envoi de l'e-mail '{Sujet}' à {Destinataire}.", sujet, to);
            return false;
        }
    }
}
