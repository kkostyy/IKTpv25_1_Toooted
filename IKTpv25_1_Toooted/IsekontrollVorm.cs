namespace IKTpv25_1_Toooted
{
    // Isekontroll: käivitab programmi sees samad kontrollid nagu ühiktestid ja näitab tulemust
    // (roheline ✓ = korras, oranž ! = hoiatus, punane ✗ = viga). Menüü Haldus → Isekontroll.
    public class IsekontrollVorm : KujundusVorm
    {
        private readonly ListView tabel;
        private readonly ProgressBar riba;
        private readonly Label lblKokku, lblDetail;
        private readonly Button btnKaivita, btnKopeeri;
        private readonly CheckBox chkKeskkond;
        private readonly List<Isekontroll.Tulemus> tulemused = new();
        private bool kaib;

        public IsekontrollVorm() : base("Isekontroll", 720, 600)
        {
            Pealkiri("Isekontroll");
            Silt("Kontrollib sisendi kontrolli, ostukorvi, paroole, andmebaasi, sisselogimist ja arve saatmist.\n" +
                 "Andmebaasi kontrollid kasutavad ajutist andmebaasi mälus, e-kirju ei saadeta.", 20, 58)
                .MaximumSize = new Size(680, 0);

            chkKeskkond = new CheckBox
            {
                Text = Keel.T("Kontrolli ka päris andmebaasi ja e-posti seadeid"),
                AutoSize = true, Location = new Point(20, 104), Checked = true, ForeColor = Teema.Tekst
            };
            Controls.Add(chkKeskkond);

            btnKaivita = Nupp("▶ Käivita kontrollid", 20, 134, true);
            btnKaivita.Click += async (s, e) => await Kaivita();
            btnKopeeri = Nupp("Kopeeri tulemused", 200, 134);
            btnKopeeri.Enabled = false;
            btnKopeeri.Click += (s, e) => Kopeeri();

            riba = new ProgressBar { Location = new Point(20, 178), Size = new Size(680, 8), Style = ProgressBarStyle.Continuous };
            Controls.Add(riba);

            lblKokku = Silt("Vajuta „Käivita kontrollid“.", 20, 194);
            lblKokku.Font = new Font("Segoe UI Semibold", 11F);

            tabel = new ListView
            {
                Location = new Point(20, 222), Size = new Size(680, 290),
                View = View.Details, FullRowSelect = true, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BorderStyle = BorderStyle.FixedSingle, BackColor = Teema.Pind, ForeColor = Teema.Tekst, ShowGroups = true
            };
            tabel.Columns.Add("", 34);
            tabel.Columns.Add(Keel.T("Kontroll"), 520);
            tabel.Columns.Add(Keel.T("Aeg"), 100, HorizontalAlignment.Right);
            tabel.SelectedIndexChanged += (s, e) => NaitaDetaili();
            Controls.Add(tabel);

            lblDetail = new Label
            {
                Location = new Point(20, 520), Size = new Size(680, 64), ForeColor = Teema.Tekst2,
                Text = Keel.T("Vali rida, et näha üksikasju.")
            };
            Controls.Add(lblDetail);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (kaib) { e.Cancel = true; return; }   // ostukorvi kontroll võib parajasti käia
            base.OnFormClosing(e);
        }

        private async Task Kaivita()
        {
            if (kaib) return;
            kaib = true;
            btnKaivita.Enabled = btnKopeeri.Enabled = chkKeskkond.Enabled = false;
            UseWaitCursor = true;
            tabel.Items.Clear();
            tabel.Groups.Clear();
            tulemused.Clear();

            var kontrollid = Isekontroll.Koik();
            if (chkKeskkond.Checked) kontrollid.AddRange(Isekontroll.Keskkond());
            riba.Maximum = kontrollid.Count;
            riba.Value = 0;

            var grupid = new Dictionary<string, ListViewGroup>();
            foreach (var k in kontrollid)
            {
                lblKokku.Text = Keel.F("Kontrollin: {0}...", k.Nimi);
                lblKokku.ForeColor = Teema.Tekst;

                // Staatilist ostukorvi puudutavad kontrollid UI lõimes (korvi muutus uuendab vorme),
                // ülejäänud taustal, et aken ei hanguks (BCrypt ja andmebaas võtavad aega)
                var t = k.UiLoimes ? Isekontroll.Kaivita(k) : await Task.Run(() => Isekontroll.Kaivita(k));
                if (IsDisposed) return;
                tulemused.Add(t);

                if (!grupid.TryGetValue(k.Grupp, out var grupp))
                {
                    grupp = new ListViewGroup(Keel.T(k.Grupp));
                    grupid[k.Grupp] = grupp;
                    tabel.Groups.Add(grupp);
                }
                var rida = new ListViewItem(new[] { Mark(t.Olek), Keel.T(k.Nimi), t.Ms + " ms" }, grupp)
                {
                    ForeColor = Varv(t.Olek), Tag = t, UseItemStyleForSubItems = true
                };
                tabel.Items.Add(rida);
                riba.Value++;
            }

            int edu = tulemused.Count(r => r.Olek == Isekontroll.Olek.Edu);
            int hoiatus = tulemused.Count(r => r.Olek == Isekontroll.Olek.Hoiatus);
            int viga = tulemused.Count(r => r.Olek == Isekontroll.Olek.Viga);
            lblKokku.Text = viga > 0
                ? Keel.F("✗ {0} kontrolli ebaõnnestus ({1} korras, {2} hoiatust)", viga, edu, hoiatus)
                : hoiatus > 0
                    ? Keel.F("✓ Kõik {0} kontrolli on korras, {1} hoiatust", edu, hoiatus)
                    : Keel.F("✓ Kõik {0} kontrolli on korras", edu);
            lblKokku.ForeColor = viga > 0 ? Teema.Viga : hoiatus > 0 ? Teema.Hoiatus : Teema.Edu;

            // Esimene viga (või hoiatus) valitakse kohe, et põhjus oleks näha
            var esimene = tabel.Items.Cast<ListViewItem>()
                .FirstOrDefault(i => ((Isekontroll.Tulemus)i.Tag!).Olek != Isekontroll.Olek.Edu);
            if (esimene != null) { esimene.Selected = true; esimene.EnsureVisible(); }

            UseWaitCursor = false;
            btnKaivita.Enabled = btnKopeeri.Enabled = chkKeskkond.Enabled = true;
            kaib = false;
        }

        private void NaitaDetaili()
        {
            if (tabel.SelectedItems.Count == 0 || tabel.SelectedItems[0].Tag is not Isekontroll.Tulemus t) return;
            lblDetail.ForeColor = Varv(t.Olek);
            lblDetail.Text = Keel.T(t.Kontroll.Grupp) + " → " + Keel.T(t.Kontroll.Nimi) + "\n" +
                             (t.Teade ?? Keel.T("Korras.")) + "  (" + t.Ms + " ms)";
        }

        private void Kopeeri()
        {
            var read = tulemused.Select(t => $"{Mark(t.Olek)} [{t.Kontroll.Grupp}] {t.Kontroll.Nimi}" +
                                             (t.Teade != null ? " – " + t.Teade : "") + $" ({t.Ms} ms)");
            Clipboard.SetText(lblKokku.Text + Environment.NewLine + string.Join(Environment.NewLine, read));
            Teade.Toast(Keel.T("Tulemused kopeeritud."), TeateTyyp.Edu, 2000);
        }

        private static string Mark(Isekontroll.Olek o) => o switch
        {
            Isekontroll.Olek.Edu => "✓",
            Isekontroll.Olek.Hoiatus => "!",
            _ => "✗"
        };

        private static Color Varv(Isekontroll.Olek o) => o switch
        {
            Isekontroll.Olek.Edu => Teema.Edu,
            Isekontroll.Olek.Hoiatus => Teema.Hoiatus,
            _ => Teema.Viga
        };
    }
}
