using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HotelApp.Services;

/// <summary>
/// Service d'édition du bon de réservation PDF avec QR Code via QuestPDF (Section 3.4 du rapport).
/// </summary>
public sealed class PdfService : IPdfService
{
    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenererBonReservationPdf(Reservation reservation, byte[] qrCodeBytes)
    {
        var clientNom = reservation.Client?.NomComplet ?? "Client";
        var clientEmail = reservation.Client?.Email ?? "-";
        var clientTel = reservation.Client?.Telephone ?? "-";
        var clientCin = reservation.Client?.CinPasseport ?? "-";
        var typeLibelle = reservation.TypeChambre?.Libelle ?? "Chambre";
        var chambreNum = reservation.Chambre?.Numero ?? "-";
        var etage = reservation.Chambre?.Etage ?? 0;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10.5f).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("HÔTEL ATLAS ROYAL").FontSize(20).Bold().FontColor("#1B365D");
                            left.Item().Text("Bon de Réservation Officiel").FontSize(12).FontColor("#C59B27").SemiBold();
                            left.Item().Text("Avenue Mohammed V, Marrakech • +212 524 00 00 00 • contact@hotelatlas.ma")
                                .FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(150).AlignRight().Column(right =>
                        {
                            right.Item().Text($"Réservation #{reservation.Id}").FontSize(13).Bold().FontColor("#1B365D");
                            right.Item().Text($"Émis le {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                            right.Item().PaddingTop(4).Background("#F3F6FA").Padding(4)
                                .Text($"Statut : {FormaterStatut(reservation.Statut)}")
                                .FontSize(9).Bold().FontColor("#1B365D");
                        });
                    });

                    col.Item().PaddingTop(10).LineHorizontal(1.5f).LineColor("#1B365D");
                });

                page.Content().PaddingVertical(18).Column(col =>
                {
                    col.Spacing(14);

                    // Informations client + QR Code
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Column(info =>
                        {
                            info.Item().Text("INFORMATIONS CLIENT").FontSize(10).Bold().FontColor("#1B365D");
                            info.Item().PaddingTop(6).Text($"Nom complet : {clientNom}");
                            info.Item().Text($"E-mail : {clientEmail}");
                            info.Item().Text($"Téléphone : {clientTel}");
                            info.Item().Text($"CIN / Passeport : {clientCin}");
                        });

                        row.ConstantItem(16);

                        row.ConstantItem(130).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(qrCol =>
                        {
                            qrCol.Item().AlignCenter().Width(95).Image(qrCodeBytes);
                            qrCol.Item().PaddingTop(4).AlignCenter().Text(reservation.CodeQR).FontSize(7.5f).FontColor(Colors.Grey.Darken2);
                        });
                    });

                    // Détails du séjour
                    col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Column(sejour =>
                    {
                        sejour.Item().Text("DÉTAILS DU SÉJOUR").FontSize(10).Bold().FontColor("#1B365D");
                        sejour.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.2f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background("#1B365D").Padding(6).Text("Type de chambre").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1B365D").Padding(6).Text("Chambre / Étage").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1B365D").Padding(6).Text("Arrivée").FontColor(Colors.White).Bold();
                                header.Cell().Background("#1B365D").Padding(6).Text("Départ").FontColor(Colors.White).Bold();
                            });

                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(typeLibelle);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text($"N° {chambreNum} (Étage {etage})");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text($"{reservation.DateArrivee:dd/MM/yyyy}");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text($"{reservation.DateDepart:dd/MM/yyyy}");
                        });

                        sejour.Item().PaddingTop(8).Text($"Nombre de nuits : {reservation.NombreNuits}   •   Nombre de voyageurs : {reservation.NbPersonnes}");
                    });

                    // Récapitulatif financier
                    col.Item().Background("#F8F9FB").Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Column(fin =>
                    {
                        fin.Item().Text("RÉCAPITULATIF FINANCIER").FontSize(10).Bold().FontColor("#1B365D");
                        fin.Item().PaddingTop(6).Row(r =>
                        {
                            r.RelativeItem().Text("Montant total du séjour");
                            r.ConstantItem(140).AlignRight().Text($"{reservation.MontantTotal:N2} DH").Bold();
                        });
                        fin.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Montant déjà réglé (acompte / paiement)");
                            r.ConstantItem(140).AlignRight().Text($"{reservation.MontantPaye:N2} DH").FontColor(Colors.Green.Darken2);
                        });
                        fin.Item().PaddingTop(4).LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten1);
                        fin.Item().PaddingTop(4).Row(r =>
                        {
                            r.RelativeItem().Text("Solde restant à régler à l'arrivée").Bold();
                            r.ConstantItem(140).AlignRight().Text($"{reservation.SoldeRestant:N2} DH").Bold().FontColor("#1B365D");
                        });
                    });

                    // Conditions de l'hôtel
                    col.Item().PaddingTop(6).Column(cond =>
                    {
                        cond.Item().Text("CONDITIONS D'ACCUEIL & D'ANNULATION").FontSize(9.5f).Bold().FontColor("#1B365D");
                        cond.Item().PaddingTop(4).Text("• Check-in à partir de 14h00 — Check-out jusqu'à 12h00.").FontSize(9);
                        cond.Item().Text("• Veuillez présenter ce bon (papier ou mobile) ainsi qu'une pièce d'identité valide à la réception.").FontSize(9);
                        cond.Item().Text("• Annulation gratuite en ligne jusqu'à la veille de la date d'arrivée depuis votre espace client.").FontSize(9);
                    });
                });

                page.Footer().AlignCenter().Text(txt =>
                {
                    txt.Span("Merci de votre confiance — Hôtel Atlas Royal • Document généré automatiquement (Code ").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    txt.Span(reservation.CodeQR).FontSize(8.5f).SemiBold().FontColor(Colors.Grey.Darken2);
                    txt.Span(")").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                });
            });
        });

        return document.GeneratePdf();
    }

    private static string FormaterStatut(string statut) => statut switch
    {
        "EnAttente" => "En attente de paiement",
        "Confirmee" => "Confirmée",
        "Annulee" => "Annulée",
        "CheckIn" => "En séjour (Check-in)",
        "CheckOut" => "Terminée (Check-out)",
        _ => statut
    };
}
