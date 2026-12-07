namespace IKTpv25_1_Toooted;

// Liides ütleb, MIDA saatja oskab, aga mitte KUIDAS.
// Rakenduses on selle taga Gmail (GmailSaatja), testis mock-klass (Moq).
public interface IEmailSaatja
{
    // Kas e-posti seaded (saatja ja rakenduse parool) on täidetud
    bool OnSeadistatud { get; }

    // Saadab ostu tšeki: HTML-kiri + PDF manusena. Viskab erindi, kui saatmine ei õnnestu.
    void SaadaTsekk(string saaja, Ost ost, string pdfFail);
}
