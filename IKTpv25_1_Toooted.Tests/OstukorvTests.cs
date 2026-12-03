using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// AAA: Arrange (ettevalmistus), Act (tegevus), Assert (kontroll)
[Collection("Ostukorv")]   // staatiline ostukorv: sama kollektsiooni klassid ei jookse korraga
public class OstukorvTests : IDisposable
{
    // Konstruktor käivitub enne IGAT testi
    public OstukorvTests() => Ostukorv.Tyhjenda();

    // Dispose käivitub pärast IGAT testi
    public void Dispose() => Ostukorv.Tyhjenda();

    [Fact]
    public void Lisa_UusToode_LisabUheRea()
    {
        // Arrange: tühi korv on konstruktoris valmis

        // Act
        string? viga = Ostukorv.Lisa(1, "Piim", 1.20m, laos: 10, kogus: 2);

        // Assert
        Assert.Null(viga);
        Assert.Single(Ostukorv.Ridad);
        Assert.Equal(2, Ostukorv.Ridad[0].Kogus);
    }

    [Fact]
    public void Lisa_SamaToodeKahesti_SuurendabKogust()
    {
        Ostukorv.Lisa(1, "Piim", 1.20m, laos: 10, kogus: 2);
        Ostukorv.Lisa(1, "Piim", 1.20m, laos: 10, kogus: 3);

        Assert.Single(Ostukorv.Ridad);
        Assert.Equal(5, Ostukorv.Ridad[0].Kogus);
    }

    [Fact]
    public void Lisa_RohkemKuiLaos_AnnabVeateate()
    {
        string? viga = Ostukorv.Lisa(1, "Piim", 1.20m, laos: 2, kogus: 3);

        Assert.NotNull(viga);
        Assert.Empty(Ostukorv.Ridad);
    }

    [Fact]
    public void Kokku_KaksToodet_LiidabRidadeSummad()
    {
        Ostukorv.Lisa(1, "Piim", 1.20m, laos: 10, kogus: 2);   // 2 × 1,20 = 2,40
        Ostukorv.Lisa(2, "Leib", 2.35m, laos: 10, kogus: 1);   // 1 × 2,35 = 2,35

        decimal kokku = Ostukorv.Kokku;

        Assert.Equal(4.75m, kokku);
    }

    [Fact]
    public void Tyhjenda_TaisKorv_EemaldabKoikRead()
    {
        Ostukorv.Lisa(1, "Piim", 1.20m, laos: 10);
        Ostukorv.Lisa(2, "Leib", 2.35m, laos: 10);

        Ostukorv.Tyhjenda();

        Assert.Empty(Ostukorv.Ridad);
        Assert.Equal(0m, Ostukorv.Kokku);
    }

    [Fact]
    public void Summa_Rida_KorrutabHinnaKogusega()
    {
        var rida = new KorvRida { Nimi = "Leib", Hind = 2.35m, Kogus = 3 };

        Assert.Equal(7.05m, rida.Summa);
    }
}
