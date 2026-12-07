namespace IKTpv25_1_Toooted;

// Päris saatmine Gmaili kaudu (seaded: menüü Haldus → E-posti seaded). Testides ei kasutata.
public class GmailSaatja : IEmailSaatja
{
    private readonly EmailSeaded _seaded = EmailSeaded.Lae();

    public bool OnSeadistatud => _seaded.OnSeadistatud;

    public void SaadaTsekk(string saaja, Ost ost, string pdfFail)
    {
        using (Keel.Ajutiselt(_seaded.TsekiKeeleKood))   // e-kiri tšeki keeles, mitte programmi keeles
            _seaded.SaadaHtml(saaja, Arve.KirjaTeema(ost), Arve.KirjaSisu(ost),
                              Arve.KirjaHtml(ost, saaja), Arve.Banner(), pdfFail);
    }
}
