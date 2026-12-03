using Microsoft.EntityFrameworkCore;

namespace IKTpv25_1_Toooted;

// Sisselogimise loogika. Andmebaas tuleb konstruktorist: rakenduses päris fail, testis SQLite mälus.
public class KasutajaTeenus
{
    private readonly ToodedContext _db;

    public KasutajaTeenus(ToodedContext db) => _db = db;

    // Tagastab kasutaja (koos kliendikaardiga) või null, kui kasutajanimi või parool on vale
    public Kasutaja? LogiSisse(string kasutajanimi, string parool)
    {
        string puhas = kasutajanimi.Trim().ToLower();
        if (puhas.Length == 0) return null;

        var kasutaja = _db.Kasutajad.Include(k => k.Klient).FirstOrDefault(k => k.Kasutajanimi == puhas);

        if (kasutaja == null || !PasswordHelper.Verify(parool, kasutaja.ParoolHash))
            return null;

        return kasutaja;
    }
}
