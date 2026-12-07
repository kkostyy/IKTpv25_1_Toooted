using IKTpv25_1_Toooted;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IKTpv25_1_Toooted.Tests;

// Baasklass: iga test saab uue tühja SQLite andmebaasi, mis on ainult mälus ja kaob pärast testi
public abstract class AndmebaasiTest : IDisposable
{
    private readonly SqliteConnection _yhendus;
    protected readonly ToodedContext Db;

    protected AndmebaasiTest()
    {
        // Mälus olev andmebaas elab seni, kuni ühendus on avatud
        _yhendus = new SqliteConnection("DataSource=:memory:");
        _yhendus.Open();

        var options = new DbContextOptionsBuilder<ToodedContext>()
            .UseSqlite(_yhendus)
            .Options;

        Db = new ToodedContext(options);   // teine konstruktor: päris andmebaasifaili ei puudutata
        Db.Database.EnsureCreated();       // loob tabelid ja algandmed mudeli järgi (ilma migratsioonideta)
    }

    public void Dispose()
    {
        Db.Dispose();
        _yhendus.Dispose();
    }
}
