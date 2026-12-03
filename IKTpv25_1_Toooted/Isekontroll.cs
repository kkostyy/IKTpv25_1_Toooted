using System.Diagnostics;
using System.Net.Mail;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IKTpv25_1_Toooted;

// Isekontroll: samad kontrollid nagu ühiktestides, aga programmi sees (menüü Haldus → Isekontroll).
// Andmebaasi kontrollid kasutavad SQLite andmebaasi mälus, e-kirju ei saadeta (võltssaatja).
// Ostukorvi kontrollid salvestavad korvi enne ja panevad selle pärast tagasi.
public static class Isekontroll
{
    public enum Olek { Edu, Hoiatus, Viga }

    public record Kontroll(string Grupp, string Nimi, Action Test, bool UiLoimes = false);

    public record Tulemus(Kontroll Kontroll, Olek Olek, string? Teade, long Ms);

    // Hoiatus: test ei kukkunud läbi, aga midagi on puudu (nt e-posti seaded)
    public class HoiatusErind(string teade) : Exception(teade);

    public static Tulemus Kaivita(Kontroll k)
    {
        var aeg = Stopwatch.StartNew();
        try
        {
            k.Test();
            return new Tulemus(k, Olek.Edu, null, aeg.ElapsedMilliseconds);
        }
        catch (HoiatusErind ex) { return new Tulemus(k, Olek.Hoiatus, ex.Message, aeg.ElapsedMilliseconds); }
        catch (Exception ex) { return new Tulemus(k, Olek.Viga, ex.Message, aeg.ElapsedMilliseconds); }
    }

    // ---------- Kontrollid ----------

    public static List<Kontroll> Koik() => new()
    {
        // Sisendi kontroll (ToodeValidaator)
        new("Sisendi kontroll", "Hind: \"2,50\" ja \"2.50\" loetakse 2,50", () =>
        {
            Tõene(ToodeValidaator.LoeHind("2,50", out decimal a), "\"2,50\" ei läinud läbi");
            Tõene(ToodeValidaator.LoeHind("2.50", out decimal b), "\"2.50\" ei läinud läbi");
            Vordne(2.50m, a); Vordne(2.50m, b);
        }),
        new("Sisendi kontroll", "Hind: tühikud ümber lubatud (\" 10 \")", () =>
        {
            Tõene(ToodeValidaator.LoeHind(" 10 ", out decimal h), "\" 10 \" ei läinud läbi");
            Vordne(10m, h);
        }),
        new("Sisendi kontroll", "Hind: \"abc\", \"-1\", tühi ja null ei sobi", () =>
        {
            foreach (var t in new[] { "abc", "-1", "", null, "100000000" })
                Väär(ToodeValidaator.LoeHind(t, out _), $"hind \"{t}\" läks läbi");
        }),
        new("Sisendi kontroll", "Kogus: täisarv 0 või rohkem", () =>
        {
            Tõene(ToodeValidaator.LoeKogus("0", out int a), "\"0\" ei läinud läbi");
            Tõene(ToodeValidaator.LoeKogus("1000", out int b), "\"1000\" ei läinud läbi");
            Vordne(0, a); Vordne(1000, b);
        }),
        new("Sisendi kontroll", "Kogus: \"-3\", \"2,5\", \"kolm\" ei sobi", () =>
        {
            foreach (var t in new[] { "-3", "2,5", "kolm", "", null })
                Väär(ToodeValidaator.LoeKogus(t, out _), $"kogus \"{t}\" läks läbi");
        }),
        new("Sisendi kontroll", "Nimetus ei tohi olla tühi", () =>
        {
            Tõene(ToodeValidaator.OnKorrektneNimi("Piim"), "\"Piim\" ei läinud läbi");
            foreach (var t in new[] { "", "   ", null })
                Väär(ToodeValidaator.OnKorrektneNimi(t), $"nimi \"{t}\" läks läbi");
        }),

        // Ostukorv (staatiline: töötab UI lõimes, korv salvestatakse ja taastatakse)
        new("Ostukorv", "Uus toode lisab ühe rea", () => Korviga(() =>
        {
            Vordne(null, Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 10, kogus: 2));
            Vordne(1, Ostukorv.Ridad.Count);
            Vordne(2, Ostukorv.Ridad[0].Kogus);
        }), UiLoimes: true),
        new("Ostukorv", "Sama toode kaks korda suurendab kogust", () => Korviga(() =>
        {
            Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 10, kogus: 2);
            Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 10, kogus: 3);
            Vordne(1, Ostukorv.Ridad.Count);
            Vordne(5, Ostukorv.Ridad[0].Kogus);
        }), UiLoimes: true),
        new("Ostukorv", "Laoseisust rohkem lisada ei saa", () => Korviga(() =>
        {
            Tõene(Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 2, kogus: 3) != null, "veateadet ei tulnud");
            Vordne(0, Ostukorv.Ridad.Count);
        }), UiLoimes: true),
        new("Ostukorv", "Kokku: 2 × 1,20 + 1 × 2,35 = 4,75", () => Korviga(() =>
        {
            Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 10, kogus: 2);
            Ostukorv.Lisa(-2, "Leib", 2.35m, laos: 10, kogus: 1);
            Vordne(4.75m, Ostukorv.Kokku);
        }), UiLoimes: true),
        new("Ostukorv", "Tühjendamine eemaldab kõik read", () => Korviga(() =>
        {
            Ostukorv.Lisa(-1, "Piim", 1.20m, laos: 10);
            Ostukorv.Tyhjenda();
            Vordne(0, Ostukorv.Ridad.Count);
            Vordne(0m, Ostukorv.Kokku);
        }), UiLoimes: true),
        new("Ostukorv", "Rea summa = hind × kogus", () =>
            Vordne(7.05m, new KorvRida { Hind = 2.35m, Kogus = 3 }.Summa)),

        // Paroolid (BCrypt)
        new("Paroolid", "Räsis pole parooli ennast", () =>
            Väär(PasswordHelper.Hash("salajane").Contains("salajane"), "räsi sisaldab parooli")),
        new("Paroolid", "Õige parool sobib, vale (suur S) ei sobi", () =>
        {
            string rasi = PasswordHelper.Hash("salajane");
            Tõene(PasswordHelper.Verify("salajane", rasi), "õige parool ei sobinud");
            Väär(PasswordHelper.Verify("Salajane", rasi), "vale parool sobis");
        }),
        new("Paroolid", "Sama parool annab erineva räsi (sool)", () =>
            Väär(PasswordHelper.Hash("salajane") == PasswordHelper.Hash("salajane"), "räsid on samad")),

        // Andmebaas (SQLite mälus)
        new("Andmebaas (mälus)", "Uues andmebaasis on 7 kategooriat", () => Mälus(db =>
            Vordne(7, db.Kategooriatabel.Count()))),
        new("Andmebaas (mälus)", "Toode ilma pildita salvestub", () => Mälus(db =>
        {
            db.Toodetabel.Add(new Toode { Toodenimetus = "Vesi", Kogus = 10, Hind = 0.99m, KategooriaId = 5 });
            db.SaveChanges();
            Vordne(1, db.Toodetabel.Count());
            Vordne(null, db.Toodetabel.Single().Pilt);
        })),
        new("Andmebaas (mälus)", "Olematu kategooria annab vea (välisvõti)", () => Mälus(db =>
        {
            db.Toodetabel.Add(new Toode { Toodenimetus = "Viga", Kogus = 1, Hind = 1m, KategooriaId = 99 });
            Viskab<DbUpdateException>(() => db.SaveChanges());
        })),
        new("Andmebaas (mälus)", "Sama kasutajanimi kaks korda annab vea", () => Mälus(db =>
        {
            db.Kasutajad.Add(new Kasutaja { Kasutajanimi = "sama", ParoolHash = "x" });
            db.Kasutajad.Add(new Kasutaja { Kasutajanimi = "sama", ParoolHash = "y" });
            Viskab<DbUpdateException>(() => db.SaveChanges());
        })),
        new("Andmebaas (mälus)", "Include laeb kategooria tooted", () => Mälus(db =>
        {
            db.Toodetabel.Add(new Toode { Toodenimetus = "Mahl", Kogus = 5, Hind = 1.50m, KategooriaId = 5 });
            db.SaveChanges();
            db.ChangeTracker.Clear();
            var joogid = db.Kategooriatabel.Include(k => k.Tooded).Single(k => k.Id == 5);
            Vordne(1, joogid.Tooded.Count);
            Vordne("Mahl", joogid.Tooded.First().Toodenimetus);
        })),

        // Sisselogimine (KasutajaTeenus + SQLite mälus)
        new("Sisselogimine", "Õiged andmed: kasutaja leitakse", () => Kasutajaga(t =>
            Vordne(Kasutaja.Omanik, (t.LogiSisse("test", "salajane") ?? throw new Exception("kasutajat ei leitud")).Roll))),
        new("Sisselogimine", "Vale parool: ei logi sisse", () => Kasutajaga(t =>
            Vordne(null, t.LogiSisse("test", "vale")))),
        new("Sisselogimine", "Tundmatu kasutaja: ei logi sisse", () => Kasutajaga(t =>
            Vordne(null, t.LogiSisse("keegi", "salajane")))),
        new("Sisselogimine", "Suured tähed ja tühikud nimes ei sega", () => Kasutajaga(t =>
            Tõene(t.LogiSisse("  TEST ", "salajane") != null, "kasutajat ei leitud"))),

        // Arve saatmine (ArveTeenus + võltssaatja, päris kirja ei saadeta)
        new("Arve saatmine", "Korrektne aadress: kiri saadetakse üks kord", () => Arvega((teenus, saatja, pdf) =>
        {
            Vordne(null, teenus.SaadaArve("ostja@pood.ee", pdf, new Ost()));
            Vordne(1, saatja.Kutsed.Count);
            Vordne("ostja@pood.ee", saatja.Kutsed[0]);
        })),
        new("Arve saatmine", "Vale aadress: kirja ei saadeta", () => Arvega((teenus, saatja, pdf) =>
        {
            foreach (var a in new[] { "", "pole-aadress", "ostja@", "ostja@pood" })
                Vordne(ArveTeenus.ViganeAadress, teenus.SaadaArve(a, pdf, new Ost()));
            Vordne(0, saatja.Kutsed.Count);
        })),
        new("Arve saatmine", "PDF puudub: kirja ei saadeta", () => Arvega((teenus, saatja, _) =>
        {
            string olematu = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pdf");
            Vordne(ArveTeenus.PdfPuudub, teenus.SaadaArve("ostja@pood.ee", olematu, new Ost()));
            Vordne(0, saatja.Kutsed.Count);
        })),
        new("Arve saatmine", "Seaded puuduvad: kirja ei saadeta", () => Arvega((teenus, saatja, pdf) =>
        {
            saatja.Seadistatud = false;
            Vordne(ArveTeenus.SeadedPuuduvad, teenus.SaadaArve("ostja@pood.ee", pdf, new Ost()));
            Vordne(0, saatja.Kutsed.Count);
        })),
        new("Arve saatmine", "Serveri viga jõuab kutsujani", () => Arvega((teenus, saatja, pdf) =>
        {
            saatja.Viga = new SmtpException("Server ei vasta");
            Viskab<SmtpException>(() => teenus.SaadaArve("ostja@pood.ee", pdf, new Ost()));
        })),
    };

    // Päris keskkond: andmebaasifail ja e-posti seaded (testprojektis neid ei käivitata)
    public static List<Kontroll> Keskkond() => new()
    {
        new("Päris keskkond", "Andmebaas avaneb", () =>
        {
            using var db = new ToodedContext();
            Tõene(db.Database.CanConnect(), "andmebaasiga ei saa ühendust: " + Kaustad.AndmebaasiFail);
            int tooteid = db.Toodetabel.Count();
            if (tooteid == 0) throw new HoiatusErind("andmebaasis pole ühtegi toodet");
        }),
        new("Päris keskkond", "Omanik-kasutaja on olemas", () =>
        {
            using var db = new ToodedContext();
            Tõene(db.Kasutajad.Any(k => k.Roll == Kasutaja.Omanik), "ühtegi omanikku pole");
        }),
        new("Päris keskkond", "E-posti seaded on täidetud", () =>
        {
            if (!EmailSeaded.Lae().OnSeadistatud)
                throw new HoiatusErind("tšekke ei saadeta automaatselt (Haldus → E-posti seaded)");
        }),
    };

    // ---------- Abi ----------

    private static void Korviga(Action test)
    {
        var vanad = Ostukorv.Ridad.ToList();
        Ostukorv.Ridad.Clear();
        try { test(); }
        finally { Ostukorv.Taasta(vanad); }
    }

    private static void Mälus(Action<ToodedContext> test)
    {
        using var yhendus = new SqliteConnection("DataSource=:memory:");
        yhendus.Open();
        var options = new DbContextOptionsBuilder<ToodedContext>().UseSqlite(yhendus).Options;
        using var db = new ToodedContext(options);
        db.Database.EnsureCreated();
        test(db);
    }

    private static void Kasutajaga(Action<KasutajaTeenus> test) => Mälus(db =>
    {
        db.Kasutajad.Add(new Kasutaja { Kasutajanimi = "test", ParoolHash = PasswordHelper.Hash("salajane"), Roll = Kasutaja.Omanik });
        db.SaveChanges();
        test(new KasutajaTeenus(db));
    });

    private static void Arvega(Action<ArveTeenus, VoltsSaatja, string> test)
    {
        string pdf = Path.GetTempFileName();
        try
        {
            var saatja = new VoltsSaatja();
            test(new ArveTeenus(saatja), saatja, pdf);
        }
        finally { File.Delete(pdf); }
    }

    // Käsitsi tehtud võltssaatja (testprojektis teeb sama Moq): jätab kutsed meelde, ei saada midagi
    private class VoltsSaatja : IEmailSaatja
    {
        public bool Seadistatud = true;
        public Exception? Viga;
        public readonly List<string> Kutsed = new();

        public bool OnSeadistatud => Seadistatud;

        public void SaadaTsekk(string saaja, Ost ost, string pdfFail)
        {
            if (Viga != null) throw Viga;
            Kutsed.Add(saaja);
        }
    }

    private static void Vordne<T>(T oodatud, T tegelik)
    {
        if (!EqualityComparer<T>.Default.Equals(oodatud, tegelik))
            throw new Exception($"oodati: {oodatud?.ToString() ?? "null"}, tegelik: {tegelik?.ToString() ?? "null"}");
    }

    private static void Tõene(bool tingimus, string teade) { if (!tingimus) throw new Exception(teade); }
    private static void Väär(bool tingimus, string teade) { if (tingimus) throw new Exception(teade); }

    private static void Viskab<T>(Action a) where T : Exception
    {
        try { a(); }
        catch (T) { return; }
        catch (Exception ex) { throw new Exception($"oodati {typeof(T).Name}, tuli {ex.GetType().Name}: {ex.Message}"); }
        throw new Exception($"oodati {typeof(T).Name}, viga ei tulnud");
    }
}
