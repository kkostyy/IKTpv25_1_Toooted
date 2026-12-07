using System.Net.Mail;
using IKTpv25_1_Toooted;
using Moq;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// Mock teeskleb e-posti saatjat: päris kirja ei saadeta, aga saab kontrollida, kas ja kuidas saatmist kutsuti
public class ArveTeenusTests : IDisposable
{
    private readonly Mock<IEmailSaatja> _saatja = new();
    private readonly ArveTeenus _teenus;
    private readonly string _pdf = Path.GetTempFileName();   // päris ajutine fail
    private readonly Ost _ost = new() { Id = 7, Summa = 2.40m };

    public ArveTeenusTests()
    {
        // Setup(...).Returns(...): seaded on "täidetud"
        _saatja.Setup(s => s.OnSeadistatud).Returns(true);

        _teenus = new ArveTeenus(_saatja.Object);   // .Object = mocki "päris" objekt
    }

    public void Dispose() => File.Delete(_pdf);

    [Fact]
    public void SaadaArve_KorrektneAadress_SaadabKirjaUheKorra()
    {
        string? viga = _teenus.SaadaArve("ostja@pood.ee", _pdf, _ost);

        Assert.Null(viga);
        _saatja.Verify(s => s.SaadaTsekk("ostja@pood.ee", _ost, _pdf), Times.Once);
    }

    [Fact]
    public void SaadaArve_TuhikudAadressiYmber_EemaldatakseEnneSaatmist()
    {
        _teenus.SaadaArve("  ostja@pood.ee ", _pdf, _ost);

        _saatja.Verify(s => s.SaadaTsekk("ostja@pood.ee", It.IsAny<Ost>(), It.IsAny<string>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("pole-aadress")]
    [InlineData("ostja@")]
    [InlineData("ostja@pood")]
    public void SaadaArve_ValeAadress_EiSaadaKirja(string? aadress)
    {
        string? viga = _teenus.SaadaArve(aadress, _pdf, _ost);

        Assert.Equal(ArveTeenus.ViganeAadress, viga);
        _saatja.Verify(s => s.SaadaTsekk(It.IsAny<string>(), It.IsAny<Ost>(), It.IsAny<string>()),
                       Times.Never);
    }

    [Fact]
    public void SaadaArve_PdfPuudub_EiSaadaKirja()
    {
        string olematu = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pdf");

        string? viga = _teenus.SaadaArve("ostja@pood.ee", olematu, _ost);

        Assert.Equal(ArveTeenus.PdfPuudub, viga);
        _saatja.Verify(s => s.SaadaTsekk(It.IsAny<string>(), It.IsAny<Ost>(), It.IsAny<string>()),
                       Times.Never);
    }

    [Fact]
    public void SaadaArve_SeadedPuuduvad_EiSaadaKirja()
    {
        _saatja.Setup(s => s.OnSeadistatud).Returns(false);

        string? viga = _teenus.SaadaArve("ostja@pood.ee", _pdf, _ost);

        Assert.Equal(ArveTeenus.SeadedPuuduvad, viga);
        _saatja.VerifyGet(s => s.OnSeadistatud, Times.Once);
        _saatja.VerifyNoOtherCalls();   // SaadaTsekk-i ei kutsutud kordagi
    }

    [Fact]
    public void SaadaArve_ServeriViga_ViskabErindi()
    {
        // Setup(...).Throws(...): mock käitub nagu maas olev e-posti server
        _saatja.Setup(s => s.SaadaTsekk(It.IsAny<string>(), It.IsAny<Ost>(), It.IsAny<string>()))
               .Throws(new SmtpException("Server ei vasta"));

        Assert.Throws<SmtpException>(() => _teenus.SaadaArve("ostja@pood.ee", _pdf, _ost));
    }
}
