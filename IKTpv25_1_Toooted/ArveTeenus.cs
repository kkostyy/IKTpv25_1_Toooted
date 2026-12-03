namespace IKTpv25_1_Toooted;

// Tšeki saatmise loogika. Teenus ei tea, kas saatja on Gmail või mock.
public class ArveTeenus
{
    public const string ViganeAadress = "Vale e-posti aadress.";
    public const string PdfPuudub = "PDF-faili ei leitud.";
    public const string SeadedPuuduvad = "E-posti seaded puuduvad.";

    private readonly IEmailSaatja _saatja;

    public ArveTeenus(IEmailSaatja saatja) => _saatja = saatja;

    // Tagastab veateate või null, kui saatmine õnnestus.
    // Saatmise viga (nt server ei vasta) jõuab erindina kutsujani.
    public string? SaadaArve(string? saaja, string pdfFail, Ost ost)
    {
        string aadress = (saaja ?? "").Trim();
        if (!EmailSeaded.OnKorrektneAadress(aadress)) return ViganeAadress;
        if (!File.Exists(pdfFail)) return PdfPuudub;
        if (!_saatja.OnSeadistatud) return SeadedPuuduvad;

        _saatja.SaadaTsekk(aadress, ost, pdfFail);
        return null;
    }
}
