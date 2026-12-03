using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// Vormi "Ühiktestid" loogika: testinimede jagamine, dotnet test väljundi ja TRX-faili lugemine
public class TestiKaivitajaTests
{
    [Theory]
    [InlineData("IKTpv25_1_Toooted.Tests.OstukorvTests.Lisa_UusToode_LisabUheRea", "OstukorvTests", "Lisa_UusToode_LisabUheRea")]
    [InlineData("IKTpv25_1_Toooted.Tests.ToodeValidaatorTests.LoeHind_KorrektneArv_Onnestub(tekst: \"2.50\", oodatud: 2.5)",
                "ToodeValidaatorTests", "LoeHind_KorrektneArv_Onnestub(tekst: \"2.50\", oodatud: 2.5)")]
    [InlineData("IlmaPunktita", "", "IlmaPunktita")]
    public void Jaga_TestiNimi_AnnabKlassiJaMeetodi(string taisnimi, string klass, string nimi)
    {
        var tulemus = TestiKaivitaja.Jaga(taisnimi);

        Assert.Equal(klass, tulemus.Klass);
        Assert.Equal(nimi, tulemus.Nimi);
    }

    [Theory]
    [InlineData("  Passed IKTpv25_1_Toooted.Tests.A.B [12 ms]", TestiKaivitaja.Olek.Labis, 12)]
    [InlineData("  Failed IKTpv25_1_Toooted.Tests.A.B [1 s]", TestiKaivitaja.Olek.Kukkus, 1000)]
    [InlineData("  Passed IKTpv25_1_Toooted.Tests.A.B [< 1 ms]", TestiKaivitaja.Olek.Labis, 1)]
    [InlineData("  Skipped IKTpv25_1_Toooted.Tests.A.B [1 m 2 s]", TestiKaivitaja.Olek.Vahele, 62000)]
    public void LoeKonsooliRida_TestiRida_LoebOlekuJaAja(string rida, TestiKaivitaja.Olek olek, double ms)
    {
        var t = TestiKaivitaja.LoeKonsooliRida(rida);

        Assert.NotNull(t);
        Assert.Equal("A", t.Klass);
        Assert.Equal("B", t.Nimi);
        Assert.Equal(olek, t.Olek);
        Assert.Equal(ms, t.Ms);
    }

    [Theory]
    [InlineData("Build succeeded.")]
    [InlineData("Total tests: 144")]
    [InlineData("")]
    public void LoeKonsooliRida_MuuRida_TagastabNull(string rida)
    {
        Assert.Null(TestiKaivitaja.LoeKonsooliRida(rida));
    }

    [Fact]
    public void LoeTrx_LabinudJaKukkunud_LoebKoik()
    {
        string fail = Path.GetTempFileName();
        try
        {
            File.WriteAllText(fail, """
                <?xml version="1.0" encoding="utf-8"?>
                <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
                  <Results>
                    <UnitTestResult testName="Ns.OstukorvTests.Kokku_KaksToodet" outcome="Passed" duration="00:00:00.0120000" />
                    <UnitTestResult testName="Ns.OstukorvTests.Summa_Rida" outcome="Failed" duration="00:00:01">
                      <Output><ErrorInfo>
                        <Message>Assert.Equal() Failure: Expected: 4.75, Actual: 6.55</Message>
                        <StackTrace>at OstukorvTests.cs:line 42</StackTrace>
                      </ErrorInfo></Output>
                    </UnitTestResult>
                  </Results>
                </TestRun>
                """);

            var tulemused = TestiKaivitaja.LoeTrx(fail);

            Assert.Equal(2, tulemused.Count);
            Assert.Equal(TestiKaivitaja.Olek.Labis, tulemused[0].Olek);
            Assert.Equal(12, tulemused[0].Ms, 3);
            Assert.Null(tulemused[0].Viga);

            var kukkus = tulemused[1];
            Assert.Equal("OstukorvTests", kukkus.Klass);
            Assert.Equal(TestiKaivitaja.Olek.Kukkus, kukkus.Olek);
            Assert.Contains("Expected: 4.75", kukkus.Viga);
            Assert.Contains("line 42", kukkus.Pinu);
        }
        finally { File.Delete(fail); }
    }

    [Fact]
    public void LeiaProjekt_ProgrammiKaustastYlespoole_LeiabCsproji()
    {
        string juur = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            string testid = Directory.CreateDirectory(Path.Combine(juur, TestiKaivitaja.ProjektiNimi)).FullName;
            string csproj = Path.Combine(testid, TestiKaivitaja.ProjektiNimi + ".csproj");
            File.WriteAllText(csproj, "<Project />");
            string bin = Directory.CreateDirectory(Path.Combine(juur, "App", "bin", "Debug", "net8.0-windows")).FullName;

            Assert.Equal(csproj, TestiKaivitaja.LeiaProjekt(bin));
        }
        finally { Directory.Delete(juur, recursive: true); }
    }

    [Fact]
    public void LeiaProjekt_ProjektiPole_TagastabNull()
    {
        string kaust = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
        try
        {
            Assert.Null(TestiKaivitaja.LeiaProjekt(kaust));
        }
        finally { Directory.Delete(kaust); }
    }
}
