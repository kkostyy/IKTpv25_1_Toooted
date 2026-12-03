using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// Isekontrolli vormi kontrollid peavad ise ka korras olema (päris keskkonna kontrolle siin ei käivitata)
[Collection("Ostukorv")]   // osa kontrolle kasutab staatilist ostukorvi
public class IsekontrollTests
{
    public static IEnumerable<object[]> Kontrollid() =>
        Isekontroll.Koik().Select(k => new object[] { k.Grupp + ": " + k.Nimi });

    [Theory]
    [MemberData(nameof(Kontrollid))]
    public void Kontroll_KoikOnKorras(string nimi)
    {
        var k = Isekontroll.Koik().Single(x => x.Grupp + ": " + x.Nimi == nimi);

        var t = Isekontroll.Kaivita(k);

        Assert.True(t.Olek == Isekontroll.Olek.Edu, t.Teade);
    }

    [Fact]
    public void Kontroll_KorvTaastatakse()
    {
        Ostukorv.Tyhjenda();
        Ostukorv.Lisa(42, "Kohuke", 0.89m, laos: 10, kogus: 3);

        foreach (var k in Isekontroll.Koik().Where(k => k.UiLoimes))
            Isekontroll.Kaivita(k);

        Assert.Single(Ostukorv.Ridad);
        Assert.Equal(42, Ostukorv.Ridad[0].Id);
        Assert.Equal(3, Ostukorv.Ridad[0].Kogus);
        Ostukorv.Tyhjenda();
    }

    [Fact]
    public void Kontroll_ViganeTest_AnnabVea()
    {
        var k = new Isekontroll.Kontroll("Test", "kukub", () => throw new Exception("katki"));

        var t = Isekontroll.Kaivita(k);

        Assert.Equal(Isekontroll.Olek.Viga, t.Olek);
        Assert.Equal("katki", t.Teade);
    }
}
