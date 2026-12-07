using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// xUnit loob iga testi jaoks uue objekti: konstruktor ja uus andmebaas tehakse enne iga testi
public class KasutajaTeenusTests : AndmebaasiTest
{
    private readonly KasutajaTeenus _teenus;

    public KasutajaTeenusTests()
    {
        Db.Kasutajad.Add(new Kasutaja
        {
            Kasutajanimi = "test",
            ParoolHash = PasswordHelper.Hash("salajane"),
            Roll = Kasutaja.Omanik
        });
        Db.SaveChanges();

        _teenus = new KasutajaTeenus(Db);
    }

    [Fact]
    public void LogiSisse_OigedAndmed_TagastabKasutaja()
    {
        var kasutaja = _teenus.LogiSisse("test", "salajane");

        Assert.NotNull(kasutaja);
        Assert.Equal(Kasutaja.Omanik, kasutaja.Roll);
    }

    [Fact]
    public void LogiSisse_ValeParool_TagastabNull()
    {
        Assert.Null(_teenus.LogiSisse("test", "vale"));
    }

    [Fact]
    public void LogiSisse_TundmatuKasutaja_TagastabNull()
    {
        Assert.Null(_teenus.LogiSisse("keegi", "salajane"));
    }

    [Fact]
    public void LogiSisse_TuhiNimi_TagastabNull()
    {
        Assert.Null(_teenus.LogiSisse("   ", "salajane"));
    }

    [Fact]
    public void LogiSisse_SuuredTahedJaTuhikud_TootabKa()
    {
        var kasutaja = _teenus.LogiSisse("  TEST ", "salajane");

        Assert.NotNull(kasutaja);
    }

    [Fact]
    public void LogiSisse_Kliendikaardiga_LaebKaKliendi()
    {
        Db.Kasutajad.Add(new Kasutaja
        {
            Kasutajanimi = "ostja",
            ParoolHash = PasswordHelper.Hash("ostja123"),
            Roll = Kasutaja.Ostja,
            Klient = new Klient { Nimi = "Mari", Kaardinumber = "100002" }
        });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();   // klient peab tulema Include'iga, mitte mälust

        var kasutaja = _teenus.LogiSisse("ostja", "ostja123");

        Assert.NotNull(kasutaja);
        Assert.NotNull(kasutaja.Klient);
        Assert.Equal("Mari", kasutaja.Klient.Nimi);
    }
}
