using IKTpv25_1_Toooted;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

public class AndmebaasiTests : AndmebaasiTest
{
    [Fact]
    public void Algandmed_UusAndmebaas_OnSeitseKategooriat()
    {
        int arv = Db.Kategooriatabel.Count();

        Assert.Equal(7, arv);
    }

    [Fact]
    public void Toode_IlmaPildita_Salvestub()
    {
        var vesi = new Toode { Toodenimetus = "Vesi", Kogus = 10, Hind = 0.99m, KategooriaId = 5 };

        Db.Toodetabel.Add(vesi);
        Db.SaveChanges();

        Assert.Equal(1, Db.Toodetabel.Count());
        Assert.Null(Db.Toodetabel.Single().Pilt);
    }

    [Fact]
    public void Toode_OlematuKategooria_AnnabVea()
    {
        var toode = new Toode { Toodenimetus = "Viga", Kogus = 1, Hind = 1m, KategooriaId = 99 };
        Db.Toodetabel.Add(toode);

        // Välisvõti: kategooriat 99 ei ole
        Assert.Throws<DbUpdateException>(() => Db.SaveChanges());
    }

    [Fact]
    public void Kategooria_MilleTootedOn_EiSaaKustutada()
    {
        Db.Toodetabel.Add(new Toode { Toodenimetus = "Piim", Kogus = 1, Hind = 1m, KategooriaId = 1 });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        Db.Kategooriatabel.Remove(Db.Kategooriatabel.Single(k => k.Id == 1));

        // DeleteBehavior.Restrict: tooted ei kustu koos kategooriaga
        Assert.Throws<DbUpdateException>(() => Db.SaveChanges());
    }

    [Fact]
    public void Kasutaja_SamaNimiKahesti_AnnabVea()
    {
        Db.Kasutajad.Add(new Kasutaja { Kasutajanimi = "sama", ParoolHash = "x" });
        Db.Kasutajad.Add(new Kasutaja { Kasutajanimi = "sama", ParoolHash = "y" });

        // Unikaalne indeks [Index(nameof(Kasutajanimi), IsUnique = true)]
        Assert.Throws<DbUpdateException>(() => Db.SaveChanges());
    }

    [Fact]
    public void Kategooria_Include_LaebKaTooted()
    {
        Db.Toodetabel.Add(new Toode { Toodenimetus = "Mahl", Kogus = 5, Hind = 1.50m, KategooriaId = 5 });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();   // unustab mälus olevad objektid, et lugeda päriselt andmebaasist

        var joogid = Db.Kategooriatabel.Include(k => k.Tooded).Single(k => k.Id == 5);

        Assert.Single(joogid.Tooded);
        Assert.Equal("Mahl", joogid.Tooded.First().Toodenimetus);
    }

    [Fact]
    public void Ost_Kustutamine_KustutabKaRead()
    {
        Db.Ostud.Add(new Ost
        {
            Aeg = DateTime.Now, Summa = 2m,
            Read = { new OstuRida { Toodenimetus = "Piim", Kogus = 1, Hind = 1m },
                     new OstuRida { Toodenimetus = "Leib", Kogus = 1, Hind = 1m } }
        });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        Db.Ostud.Remove(Db.Ostud.Single());   // read pole mälus: kustutab andmebaas (ON DELETE CASCADE)
        Db.SaveChanges();

        Assert.Equal(0, Db.OstuRead.Count());
    }

    [Fact]
    public void Klient_Kustutamine_OstJaabAlles()
    {
        var klient = new Klient { Nimi = "Mari", Kaardinumber = "100001" };
        Db.Ostud.Add(new Ost { Aeg = DateTime.Now, Summa = 1m, Klient = klient });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        Db.Kliendid.Remove(Db.Kliendid.Single());
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        var ost = Db.Ostud.Single();   // ON DELETE SET NULL
        Assert.Null(ost.KlientId);
    }

    [Fact]
    public void Toode_Kustutamine_MyygiridaJaabAlles()
    {
        var toode = new Toode { Toodenimetus = "Piim", Kogus = 5, Hind = 1m, KategooriaId = 1 };
        Db.Toodetabel.Add(toode);
        Db.SaveChanges();
        Db.Ostud.Add(new Ost { Aeg = DateTime.Now, Summa = 1m, Read = { new OstuRida { ToodeId = toode.Id, Toodenimetus = "Piim", Kogus = 1, Hind = 1m } } });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        Db.Toodetabel.Remove(Db.Toodetabel.Single());
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        var rida = Db.OstuRead.Single();
        Assert.Null(rida.ToodeId);
        Assert.Equal("Piim", rida.Toodenimetus);   // nimi salvestati ostu hetkel
    }

    [Fact]
    public void Toode_HindKahekohaline_SalvestubTapselt()
    {
        Db.Toodetabel.Add(new Toode { Toodenimetus = "Juust", Kogus = 1, Hind = 4.99m, KategooriaId = 1 });
        Db.SaveChanges();
        Db.ChangeTracker.Clear();

        Assert.Equal(4.99m, Db.Toodetabel.Single().Hind);
    }
}
