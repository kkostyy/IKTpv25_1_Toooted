using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace IKTpv25_1_Toooted;

// Käivitab testprojekti IKTpv25_1_Toooted.Tests (dotnet test) eraldi protsessis ja loeb tulemused.
// Eraldi protsess: testid ei puuduta selle programmi ostukorvi ega andmebaasi.
// Töötab arendaja arvutis, kus on lähtekood ja .NET SDK (installitud programmis testprojekti pole).
public static class TestiKaivitaja
{
    public const string ProjektiNimi = "IKTpv25_1_Toooted.Tests";

    public enum Olek { Labis, Kukkus, Vahele }

    public record Tulemus(string Klass, string Nimi, Olek Olek, double Ms, string? Viga = null, string? Pinu = null);

    // Otsib testprojekti programmi kaustast ülespoole (nt bin\Debug\net8.0-windows → lahenduse kaust)
    public static string? LeiaProjekt(string? algus = null)
    {
        var kaust = new DirectoryInfo(algus ?? AppContext.BaseDirectory);
        for (int i = 0; kaust != null && i < 8; i++, kaust = kaust.Parent)
        {
            string fail = Path.Combine(kaust.FullName, ProjektiNimi, ProjektiNimi + ".csproj");
            if (File.Exists(fail)) return fail;
        }
        return null;
    }

    // "Nimeruum.Klass.Meetod(a: 1)" → ("Klass", "Meetod(a: 1)")
    public static (string Klass, string Nimi) Jaga(string taisnimi)
    {
        int sulg = taisnimi.IndexOf('(');
        string pea = sulg >= 0 ? taisnimi[..sulg] : taisnimi;
        string lisa = sulg >= 0 ? taisnimi[sulg..] : "";
        var osad = pea.Split('.');
        if (osad.Length < 2) return ("", taisnimi);
        return (osad[^2], osad[^1] + lisa);
    }

    // dotnet test konsooli rida: "  Passed Nimeruum.Klass.Meetod [12 ms]"
    private static readonly Regex KonsooliRida = new(@"^\s*(Passed|Failed|Skipped)\s+(.+?)\s+\[([^\]]*)\]\s*$");

    public static Tulemus? LoeKonsooliRida(string rida)
    {
        var m = KonsooliRida.Match(rida);
        if (!m.Success) return null;
        var (klass, nimi) = Jaga(m.Groups[2].Value);
        var olek = m.Groups[1].Value switch { "Passed" => Olek.Labis, "Failed" => Olek.Kukkus, _ => Olek.Vahele };
        return new Tulemus(klass, nimi, olek, LoeMs(m.Groups[3].Value));
    }

    // "12 ms", "< 1 ms", "1 s", "1 m 2 s"
    private static double LoeMs(string aeg)
    {
        double ms = 0;
        foreach (Match m in Regex.Matches(aeg, @"(\d+)\s*(ms|s|m)\b"))
        {
            double v = double.Parse(m.Groups[1].Value);
            ms += m.Groups[2].Value switch { "ms" => v, "s" => v * 1000, _ => v * 60000 };
        }
        return ms;
    }

    // TRX (Visual Studio testitulemuste fail): iga testi olek, aeg, veateade ja pinu
    public static List<Tulemus> LoeTrx(string fail)
    {
        XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
        var doc = XDocument.Load(fail);
        var tulemused = new List<Tulemus>();
        foreach (var r in doc.Descendants(ns + "UnitTestResult"))
        {
            var (klass, nimi) = Jaga((string?)r.Attribute("testName") ?? "");
            var olek = ((string?)r.Attribute("outcome")) switch
            {
                "Passed" => Olek.Labis,
                "Failed" or "Error" or "Timeout" or "Aborted" => Olek.Kukkus,
                _ => Olek.Vahele
            };
            double ms = TimeSpan.TryParse((string?)r.Attribute("duration"), out var d) ? d.TotalMilliseconds : 0;
            var info = r.Element(ns + "Output")?.Element(ns + "ErrorInfo");
            tulemused.Add(new Tulemus(klass, nimi, olek, ms,
                info?.Element(ns + "Message")?.Value.Trim(), info?.Element(ns + "StackTrace")?.Value.Trim()));
        }
        return tulemused;
    }

    // Käivitab testid. reaKaupa: iga konsooli rida (ehitamine + testid). Tagastab TRX-i tulemused
    // või viskab erindi, kui testprojekt ei ehitunud.
    public static async Task<List<Tulemus>> Kaivita(string projekt, Action<string> reaKaupa, CancellationToken katkesta)
    {
        string ajutine = Path.Combine(Path.GetTempPath(), "ToodedTestid", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        string trx = Path.Combine(ajutine, "tulemused.trx");

        // -o: ehitatakse eraldi kausta, sest töötava programmi exe on lukus
        var info = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(projekt)!
        };
        foreach (var a in new[] { "test", projekt, "-o", Path.Combine(ajutine, "bin"), "--nologo",
                                  "--results-directory", ajutine,
                                  "--logger", "trx;LogFileName=" + trx,
                                  "--logger", "console;verbosity=normal" })
            info.ArgumentList.Add(a);
        info.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";   // "Passed"/"Failed" alati inglise keeles
        info.Environment["DOTNET_NOLOGO"] = "1";
        info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var p = new Process { StartInfo = info };
        var vead = new List<string>();
        p.OutputDataReceived += (s, e) =>
        {
            if (e.Data == null) return;
            if (e.Data.Contains(": error ")) lock (vead) vead.Add(e.Data.Trim());
            reaKaupa(e.Data);
        };
        p.ErrorDataReceived += (s, e) => { if (e.Data != null) { lock (vead) vead.Add(e.Data.Trim()); reaKaupa(e.Data); } };

        try { p.Start(); }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException(".NET SDK (käsk dotnet) puudub. Paigalda .NET 8 SDK või käivita testid Visual Studios.");
        }
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        using (katkesta.Register(() => { try { p.Kill(entireProcessTree: true); } catch { } }))
            await p.WaitForExitAsync();
        katkesta.ThrowIfCancellationRequested();

        if (!File.Exists(trx))
        {
            string tekst = vead.Count > 0 ? string.Join("\n", vead.Distinct().Take(8)) : "dotnet test lõppes koodiga " + p.ExitCode;
            throw new InvalidOperationException("Testprojekt ei ehitunud:\n" + tekst);
        }
        return LoeTrx(trx);
    }
}
