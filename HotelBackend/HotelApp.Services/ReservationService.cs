using System.Data;
using HotelApp.Core;
using HotelApp.Data;
namespace HotelApp.Services;

public class ReservationService(Db db)
{
    public Reservation Creer(int clientId, int typeId, DateTime arrivee, DateTime depart, int nb)
    {
        arrivee = arrivee.Date; depart = depart.Date;
        if (arrivee < DateTime.Today || depart <= arrivee || nb < 1) throw new ArgumentException("Dates ou nombre de personnes invalides.");
        using var c = db.Open();
        // Serializable + verrou : empêche deux clients de prendre la même chambre en même temps
        using var t = c.BeginTransaction(IsolationLevel.Serializable);
        var r = new Reservation { ClientId = clientId, DateArrivee = arrivee, DateDepart = depart, NbPersonnes = nb, CodeQR = Guid.NewGuid().ToString("N") };
        using (var rd = Db.Cmd(c, t, @"SELECT TOP 1 ch.Id, tc.TarifNuit FROM Chambre ch WITH(UPDLOCK,HOLDLOCK) JOIN TypeChambre tc ON tc.Id=ch.TypeChambreId
            WHERE tc.Id=@T AND tc.Capacite>=@Nb AND ch.Statut<>'Maintenance' AND NOT EXISTS(SELECT 1 FROM Reservation x
            WHERE x.ChambreId=ch.Id AND x.Statut<>'Annulee' AND x.DateArrivee<@D AND @A<x.DateDepart)",
            ("@T", typeId), ("@Nb", nb), ("@A", arrivee), ("@D", depart)).ExecuteReader())
        {
            if (!rd.Read()) throw new InvalidOperationException("Aucune chambre disponible.");
            r.ChambreId = rd.GetInt32(0);
            r.MontantTotal = (depart - arrivee).Days * rd.GetDecimal(1);
        }
        r.Id = (int)Db.Cmd(c, t, @"INSERT INTO Reservation(ClientId,ChambreId,DateArrivee,DateDepart,NbPersonnes,MontantTotal,CodeQR)
            OUTPUT INSERTED.Id VALUES(@C,@Ch,@A,@D,@Nb,@M,@Q)", ("@C", clientId), ("@Ch", r.ChambreId), ("@A", arrivee),
            ("@D", depart), ("@Nb", nb), ("@M", r.MontantTotal), ("@Q", r.CodeQR)).ExecuteScalar()!;
        t.Commit();
        return r;
    }

    public void Payer(int reservationId, decimal montant, string mode, string? reference = null)
    {
        if (montant <= 0) throw new ArgumentException("Montant invalide.");
        using var c = db.Open();
        using var t = c.BeginTransaction(IsolationLevel.Serializable);
        var total = Db.Cmd(c, t, "SELECT MontantTotal FROM Reservation WITH(UPDLOCK) WHERE Id=@Id AND Statut<>'Annulee'", ("@Id", reservationId)).ExecuteScalar()
            as decimal? ?? throw new InvalidOperationException("Réservation introuvable ou annulée.");
        var paye = (decimal)Db.Cmd(c, t, "SELECT ISNULL(SUM(Montant),0) FROM Paiement WHERE ReservationId=@Id", ("@Id", reservationId)).ExecuteScalar()!;
        if (paye + montant > total) throw new InvalidOperationException($"Le paiement dépasse le solde ({total - paye} DH).");
        Db.Cmd(c, t, "INSERT INTO Paiement(ReservationId,Montant,Mode,Reference) VALUES(@Id,@M,@Mo,@R)",
            ("@Id", reservationId), ("@M", montant), ("@Mo", mode), ("@R", reference)).ExecuteNonQuery();
        if (paye + montant >= total * 0.30m) // acompte de 30 % : à adapter
            Db.Cmd(c, t, "UPDATE Reservation SET Statut='Confirmee' WHERE Id=@Id AND Statut='EnAttente'", ("@Id", reservationId)).ExecuteNonQuery();
        t.Commit();
    }

    // Annulation client : au moins 48 h avant (règle à adapter)
    public bool Annuler(int id, int clientId) => db.Exec(@"UPDATE Reservation SET Statut='Annulee' WHERE Id=@Id AND ClientId=@C
        AND Statut IN('EnAttente','Confirmee') AND DateArrivee>=DATEADD(day,2,CAST(GETDATE() AS DATE))", ("@Id", id), ("@C", clientId)) == 1;

    public bool CheckIn(int id) => Changer(id, "Confirmee", "CheckIn", "Occupee");
    public bool CheckOut(int id) => Changer(id, "CheckIn", "CheckOut", "Disponible");
    bool Changer(int id, string de, string vers, string etatChambre) => db.Exec(@"SET XACT_ABORT ON; BEGIN TRAN;
        UPDATE Reservation SET Statut=@V WHERE Id=@Id AND Statut=@De;
        IF @@ROWCOUNT=1 UPDATE Chambre SET Statut=@E WHERE Id=(SELECT ChambreId FROM Reservation WHERE Id=@Id);
        COMMIT;", ("@Id", id), ("@De", de), ("@V", vers), ("@E", etatChambre)) > 0;

    // Alertes et tableau de bord
    public List<int> ArriveesDuJour() => db.Query("SELECT Id FROM Reservation WHERE DateArrivee=CAST(GETDATE() AS DATE) AND Statut='Confirmee'", r => r.GetInt32(0));
    public List<int> DepartsDuJour() => db.Query("SELECT Id FROM Reservation WHERE DateDepart=CAST(GETDATE() AS DATE) AND Statut='Arrivee'", r => r.GetInt32(0));
    public List<(int Annee, int Mois, decimal Total)> CaParMois() => db.Query(
        "SELECT YEAR(DatePaiement),MONTH(DatePaiement),SUM(Montant) FROM Paiement GROUP BY YEAR(DatePaiement),MONTH(DatePaiement) ORDER BY 1,2",
        r => (r.GetInt32(0), r.GetInt32(1), r.GetDecimal(2)));
    public List<(string Statut, int Nombre)> ParStatut() => db.Query("SELECT Statut,COUNT(*) FROM Reservation GROUP BY Statut", r => (r.GetString(0), r.GetInt32(1)));
}
