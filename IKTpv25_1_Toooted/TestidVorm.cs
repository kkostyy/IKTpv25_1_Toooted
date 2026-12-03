using System.Text;

namespace IKTpv25_1_Toooted
{
    // Ühiktestid programmi sees: käivitab testprojekti IKTpv25_1_Toooted.Tests ja näitab tulemust
    // (roheline ✓ = läbis, punane ✗ = kukkus). Menüü Haldus → Ühiktestid.
    public class TestidVorm : KujundusVorm
    {
        private readonly ListView tabel;
        private readonly ProgressBar riba;
        private readonly Label lblKokku;
        private readonly TextBox txtDetail;
        private readonly Button btnKaivita, btnKatkesta, btnKopeeri;
        private readonly CheckBox chkKukkunud;
        private readonly string? projekt = TestiKaivitaja.LeiaProjekt();
        private List<TestiKaivitaja.Tulemus> tulemused = new();
        private CancellationTokenSource? katkesta;

        public TestidVorm() : base("Ühiktestid", 760, 640)
        {
            Pealkiri("Ühiktestid");
            Silt(projekt != null
                    ? Keel.T("Testprojekt:") + " " + projekt
                    : Keel.T("Testprojekti ei leitud. Testid saab käivitada ainult arendaja arvutis, kus on lähtekood."), 20, 58)
                .MaximumSize = new Size(720, 0);

            btnKaivita = Nupp("▶ Käivita testid", 20, 92, true);
            btnKaivita.Enabled = projekt != null;
            btnKaivita.Click += async (s, e) => await Kaivita();
            btnKatkesta = Nupp("Katkesta", 180, 92);
            btnKatkesta.Enabled = false;
            btnKatkesta.Click += (s, e) => katkesta?.Cancel();
            btnKopeeri = Nupp("Kopeeri tulemused", 290, 92);
            btnKopeeri.Enabled = false;
            btnKopeeri.Click += (s, e) => Kopeeri();

            chkKukkunud = new CheckBox
            {
                Text = Keel.T("Näita ainult kukkunud"), AutoSize = true, Location = new Point(560, 98), ForeColor = Teema.Tekst
            };
            chkKukkunud.CheckedChanged += (s, e) => Taida();
            Controls.Add(chkKukkunud);

            riba = new ProgressBar { Location = new Point(20, 136), Size = new Size(720, 8), Style = ProgressBarStyle.Marquee, Visible = false };
            Controls.Add(riba);

            lblKokku = Silt(projekt != null ? "Vajuta „Käivita testid“. Esimesel korral ehitatakse projekt (~30 s)." : "", 20, 152);
            lblKokku.Font = new Font("Segoe UI Semibold", 11F);
            lblKokku.MaximumSize = new Size(720, 0);

            tabel = new ListView
            {
                Location = new Point(20, 182), Size = new Size(720, 300),
                View = View.Details, FullRowSelect = true, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BorderStyle = BorderStyle.FixedSingle, BackColor = Teema.Pind, ForeColor = Teema.Tekst, ShowGroups = true
            };
            tabel.Columns.Add("", 30);
            tabel.Columns.Add(Keel.T("Test"), 590);
            tabel.Columns.Add(Keel.T("Aeg"), 76, HorizontalAlignment.Right);
            tabel.SelectedIndexChanged += (s, e) => NaitaDetaili();
            Controls.Add(tabel);

            txtDetail = new TextBox
            {
                Location = new Point(20, 492), Size = new Size(720, 132), Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9F), BackColor = Teema.PindAlt, ForeColor = Teema.Tekst2,
                Text = Keel.T("Vali test, et näha veateadet (Expected / Actual) ja koodirida.")
            };
            Controls.Add(txtDetail);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            katkesta?.Cancel();   // dotnet test protsess suletakse koos aknaga
            base.OnFormClosing(e);
        }

        private async Task Kaivita()
        {
            if (projekt == null || katkesta != null) return;
            katkesta = new CancellationTokenSource();
            btnKaivita.Enabled = btnKopeeri.Enabled = false;
            btnKatkesta.Enabled = true;
            riba.Visible = true;
            tulemused = new List<TestiKaivitaja.Tulemus>();
            tabel.Items.Clear();
            tabel.Groups.Clear();
            txtDetail.Clear();
            lblKokku.ForeColor = Teema.Tekst;
            lblKokku.Text = Keel.T("Ehitan testprojekti...");

            int labis = 0, kukkus = 0;
            try
            {
                // Konsooli read tulevad taustalõimest: arvud ja olek uuendatakse UI lõimes
                var lopp = await TestiKaivitaja.Kaivita(projekt, rida =>
                {
                    var t = TestiKaivitaja.LoeKonsooliRida(rida);
                    if (t == null || IsDisposed) return;
                    try
                    {
                        BeginInvoke(() =>
                        {
                            if (t.Olek == TestiKaivitaja.Olek.Kukkus) kukkus++; else labis++;
                            lblKokku.Text = Keel.F("Käivitan teste... läbis {0}, kukkus {1}", labis, kukkus);
                            lblKokku.ForeColor = kukkus > 0 ? Teema.Viga : Teema.Tekst;
                        });
                    }
                    catch (InvalidOperationException) { }   // aken suleti vahepeal
                }, katkesta.Token);

                if (IsDisposed) return;
                tulemused = lopp;
                Taida();
                NaitaKokkuvotet();
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) { lblKokku.Text = Keel.T("Katkestatud."); lblKokku.ForeColor = Teema.Hoiatus; }
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                lblKokku.Text = Keel.T("Teste ei saanud käivitada.");
                lblKokku.ForeColor = Teema.Viga;
                txtDetail.ForeColor = Teema.Viga;
                txtDetail.Text = ex.Message.Replace("\n", Environment.NewLine);
            }
            finally
            {
                katkesta?.Dispose();
                katkesta = null;
                if (!IsDisposed)
                {
                    riba.Visible = false;
                    btnKaivita.Enabled = true;
                    btnKatkesta.Enabled = false;
                    btnKopeeri.Enabled = tulemused.Count > 0;
                }
            }
        }

        private void NaitaKokkuvotet()
        {
            int labis = tulemused.Count(t => t.Olek == TestiKaivitaja.Olek.Labis);
            int kukkus = tulemused.Count(t => t.Olek == TestiKaivitaja.Olek.Kukkus);
            int vahele = tulemused.Count(t => t.Olek == TestiKaivitaja.Olek.Vahele);
            lblKokku.Text = kukkus > 0
                ? Keel.F("✗ {0} testi {1}-st kukkus läbi", kukkus, tulemused.Count)
                : Keel.F("✓ Kõik {0} testi läbisid", labis);
            if (vahele > 0) lblKokku.Text += " " + Keel.F("({0} vahele jäetud)", vahele);
            lblKokku.ForeColor = kukkus > 0 ? Teema.Viga : Teema.Edu;

            // Esimene kukkunud test valitakse kohe, et viga oleks näha
            var esimene = tabel.Items.Cast<ListViewItem>()
                .FirstOrDefault(i => ((TestiKaivitaja.Tulemus)i.Tag!).Olek == TestiKaivitaja.Olek.Kukkus);
            if (esimene != null) { esimene.Selected = true; esimene.EnsureVisible(); }
        }

        // Tabel klasside kaupa (iga testklass on oma grupp), kukkunud ees
        private void Taida()
        {
            tabel.BeginUpdate();
            tabel.Items.Clear();
            tabel.Groups.Clear();
            var naita = tulemused.Where(t => !chkKukkunud.Checked || t.Olek == TestiKaivitaja.Olek.Kukkus);
            foreach (var klass in naita.GroupBy(t => t.Klass)
                                       .OrderByDescending(g => g.Any(t => t.Olek == TestiKaivitaja.Olek.Kukkus))
                                       .ThenBy(g => g.Key))
            {
                int kukkus = klass.Count(t => t.Olek == TestiKaivitaja.Olek.Kukkus);
                var grupp = new ListViewGroup(klass.Key + "  (" + klass.Count() + (kukkus > 0 ? ", ✗ " + kukkus : "") + ")");
                tabel.Groups.Add(grupp);
                foreach (var t in klass.OrderBy(t => t.Olek == TestiKaivitaja.Olek.Kukkus ? 0 : 1).ThenBy(t => t.Nimi))
                    tabel.Items.Add(new ListViewItem(new[] { Mark(t.Olek), t.Nimi, Aeg(t.Ms) }, grupp)
                    {
                        ForeColor = Varv(t.Olek), Tag = t, UseItemStyleForSubItems = true
                    });
            }
            tabel.EndUpdate();
        }

        private void NaitaDetaili()
        {
            if (tabel.SelectedItems.Count == 0 || tabel.SelectedItems[0].Tag is not TestiKaivitaja.Tulemus t) return;
            txtDetail.ForeColor = t.Olek == TestiKaivitaja.Olek.Kukkus ? Teema.Viga : Teema.Tekst2;
            var sb = new StringBuilder();
            sb.AppendLine(t.Klass + "." + t.Nimi);
            sb.AppendLine(t.Olek switch
            {
                TestiKaivitaja.Olek.Labis => Keel.T("✓ Läbis"),
                TestiKaivitaja.Olek.Kukkus => Keel.T("✗ Kukkus läbi"),
                _ => Keel.T("Vahele jäetud")
            } + "  (" + Aeg(t.Ms) + ")");
            if (t.Viga != null) { sb.AppendLine(); sb.AppendLine(t.Viga); }
            if (t.Pinu != null) { sb.AppendLine(); sb.AppendLine(t.Pinu); }
            txtDetail.Text = sb.ToString().Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }

        private void Kopeeri()
        {
            var sb = new StringBuilder(lblKokku.Text).AppendLine();
            foreach (var t in tulemused.OrderBy(t => t.Klass).ThenBy(t => t.Nimi))
            {
                sb.AppendLine($"{Mark(t.Olek)} {t.Klass}.{t.Nimi} ({Aeg(t.Ms)})");
                if (t.Viga != null) sb.AppendLine("    " + t.Viga.Replace("\n", "\n    "));
            }
            Clipboard.SetText(sb.ToString());
            Teade.Toast(Keel.T("Tulemused kopeeritud."), TeateTyyp.Edu, 2000);
        }

        private static string Aeg(double ms) => ms < 1 ? "< 1 ms" : ms < 1000 ? $"{ms:0} ms" : $"{ms / 1000:0.0} s";

        private static string Mark(TestiKaivitaja.Olek o) => o switch
        {
            TestiKaivitaja.Olek.Labis => "✓",
            TestiKaivitaja.Olek.Kukkus => "✗",
            _ => "–"
        };

        private static Color Varv(TestiKaivitaja.Olek o) => o switch
        {
            TestiKaivitaja.Olek.Labis => Teema.Edu,
            TestiKaivitaja.Olek.Kukkus => Teema.Viga,
            _ => Teema.TekstNork
        };
    }
}
