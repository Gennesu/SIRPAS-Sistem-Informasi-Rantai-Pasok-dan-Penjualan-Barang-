using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Tests.TestSupport;
using Platform.Web.Data;
using Platform.Web.Modules.Catalog.Domain;
using Platform.Web.SharedKernel;

namespace Platform.Tests.Infrastructure;

/// <summary>Kelompok F: database (restart, seeder idempoten, reset eksplisit, penjaga skema, database baru).</summary>
public sealed class DatabaseLifecycleTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "platform-v3-db-" + Guid.NewGuid().ToString("N"));

    public DatabaseLifecycleTests()
    {
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch { /* abaikan */ }
    }

    private string DbFile => Path.Combine(_dir, "app.db");

    [Theory]
    [InlineData("MariaDB")]
    [InlineData("PostgreSQL")]
    public void Skema_server_memakai_nama_Indonesia_dan_membatasi_pembayaran_berhasil(string provider)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        if (provider == "MariaDB")
            options.UseMySql("Server=localhost;Database=sirpas", new MariaDbServerVersion(new Version(10, 11)));
        else
            options.UseNpgsql("Host=localhost;Database=sirpas");
        using var db = new AppDbContext(options.Options, FixedBusinessContext.Anonymous());
        var ddl = db.Database.GenerateCreateScript();
        Assert.Contains("IdPesananKonsumen", ddl);
        Assert.Contains("UX_Pembayaran_SatuBerhasilPerPesanan", ddl);
        Assert.Contains("'Berhasil'", ddl);
        Assert.DoesNotContain("ConsumerOrderId", ddl);
        Assert.Contains("JenisSumber", ddl);
        Assert.DoesNotContain("SourceType", ddl);
    }

    private ServiceProvider Services(bool seedDemo, bool reset)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IBusinessContext>(FixedBusinessContext.Anonymous());
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={DbFile}"));
        services.AddSingleton<IOptions<DemoOptions>>(Options.Create(new DemoOptions { SeedDummyData = seedDemo, ResetDatabaseOnStart = reset }));
        return services.BuildServiceProvider();
    }

    private static IConfiguration Config() => new ConfigurationBuilder().AddInMemoryCollection().Build();

    private async Task InitAsync(bool seedDemo, bool reset)
    {
        using var sp = Services(seedDemo, reset);
        await DbSeeder.InitializeAsync(sp, Config());
        SqliteConnection.ClearAllPools();
    }

    private async Task<int> CountAsync(string table)
    {
        await using var c = new SqliteConnection($"Data Source={DbFile};Mode=ReadOnly");
        await c.OpenAsync();
        await using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM \"{table}\"";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task F5_Database_baru_dapat_dibuat_diberi_penanda_skema_dan_roles_enam_aktor_tersedia()
    {
        await InitAsync(seedDemo: false, reset: false);

        Assert.Equal(5, await CountAsync("Peran"));
        using var sp = Services(false, false);
        using var db = sp.GetRequiredService<AppDbContext>();
        Assert.Equal(DbSeeder.SchemaVersion, await DbSeeder.ReadSchemaVersionAsync(db));
        var names = await db.Roles.Select(r => r.Name).ToListAsync();
        Assert.Equal(new[] { "ADMIN", "CONSUMER", "GROSSIER", "LIVESTOCK", "RETAIL" }, names.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Migrasi_V3_mempertahankan_pesanan_dan_melindungi_kolom_tambahan(bool kolomTambahan)
    {
        await using var c = new SqliteConnection($"Data Source={DbFile}");
        await c.OpenAsync();
        await using var cmd = c.CreateCommand();
        using var reader = new StreamReader(typeof(DatabaseLifecycleTests).Assembly
            .GetManifestResourceStream("Platform.Tests.Infrastructure.SkemaV3.sql")!);
        cmd.CommandText = await reader.ReadToEndAsync();
        await cmd.ExecuteNonQueryAsync();
        cmd.CommandText = """
            INSERT INTO __PlatformSchema VALUES ('SchemaVersion','3'), ('DemoImagesV1','done');
            INSERT INTO Orders (Id, Number, BuyerBusinessId, SellerBusinessId, BuyerName, SellerName,
                Status, Fulfillment, Subtotal, DeliveryFee, TotalAmount, CreatedAt, UpdatedAt, Version, Note)
            VALUES (17,'PO-17',1,2,'Warung','Agen','Delivered','Delivery',8000,1000,9000,'2026-01-01','2026-01-01',5,'Pending');
            UPDATE sqlite_sequence SET seq=45 WHERE name='Orders';
            """;
        await cmd.ExecuteNonQueryAsync();
        if (kolomTambahan)
        {
            cmd.CommandText = "ALTER TABLE Orders ADD COLUMN KodeKhusus TEXT DEFAULT 'ABC'";
            await cmd.ExecuteNonQueryAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => InitAsync(false, false));
            cmd.CommandText = "SELECT KodeKhusus FROM Orders WHERE Id=17";
            Assert.Equal("ABC", await cmd.ExecuteScalarAsync());
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name='Pesanan'";
            Assert.Equal(0L, await cmd.ExecuteScalarAsync());
            return;
        }

        await InitAsync(false, false);
        await InitAsync(false, false);
        cmd.CommandText = "SELECT Status || '/' || CaraPemenuhan || '/' || Catatan FROM Pesanan WHERE Id=17 AND Versi=5 AND JumlahTotal='9000'";
        Assert.Equal("Dikirim/Pengiriman/Pending", await cmd.ExecuteScalarAsync());
        cmd.CommandText = "SELECT seq FROM sqlite_sequence WHERE name='Pesanan'";
        Assert.Equal(45L, await cmd.ExecuteScalarAsync());
        cmd.CommandText = "SELECT Nilai FROM __SkemaAplikasi WHERE Kunci='GambarDemoV1'";
        Assert.Equal("selesai", await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task Migrasi_V4_mengganti_nama_kolom_sumber_penjualan_dan_mempertahankan_indeks_unik()
    {
        await InitAsync(false, false);
        await using var c = new SqliteConnection($"Data Source={DbFile}");
        await c.OpenAsync();
        await using var cmd = c.CreateCommand();
        cmd.CommandText = """
            ALTER TABLE Penjualan RENAME COLUMN JenisSumber TO SourceType;
            DROP INDEX IX_Penjualan_IdUsaha_JenisSumber_IdSumber;
            CREATE UNIQUE INDEX IX_Penjualan_IdUsaha_SourceType_IdSumber ON Penjualan (IdUsaha, SourceType, IdSumber);
            UPDATE __SkemaAplikasi SET Nilai='4' WHERE Kunci='VersiSkema';
            INSERT INTO Penjualan (IdUsaha, Nomor, WaktuPenjualan, JumlahTotal, MetodePembayaran, Status, SourceType, IdSumber)
            VALUES (1, 'J-01', '2026-01-01', 8000, 'TUNAI', 'Dikonfirmasi', 'PESANAN_KONSUMEN', 17);
            """;
        await cmd.ExecuteNonQueryAsync();

        await InitAsync(false, false);
        await InitAsync(false, false);
        cmd.CommandText = "SELECT JenisSumber FROM Penjualan WHERE IdSumber=17";
        Assert.Equal("PESANAN_KONSUMEN", await cmd.ExecuteScalarAsync());
        cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Penjualan') WHERE name='SourceType'";
        Assert.Equal(0L, await cmd.ExecuteScalarAsync());
        cmd.CommandText = """
            INSERT INTO Penjualan (IdUsaha, Nomor, WaktuPenjualan, JumlahTotal, MetodePembayaran, Status, JenisSumber, IdSumber)
            VALUES (1, 'J-02', '2026-01-01', 8000, 'TUNAI', 'Dikonfirmasi', 'PESANAN_KONSUMEN', 17)
            """;
        var duplikat = await Assert.ThrowsAsync<SqliteException>(() => cmd.ExecuteNonQueryAsync());
        Assert.Equal(2067, duplikat.SqliteExtendedErrorCode);

        using var sp = Services(false, false);
        using var db = sp.GetRequiredService<AppDbContext>();
        Assert.Equal(DbSeeder.SchemaVersion, await DbSeeder.ReadSchemaVersionAsync(db));
        Assert.Equal("CONSUMER_ORDER", await db.Sales.IgnoreQueryFilters().Select(s => s.SourceType).SingleAsync());
    }

    [Fact]
    public async Task F2_F3_Restart_mempertahankan_data_dan_seeder_berulang_tidak_membuat_data_ganda()
    {
        await InitAsync(seedDemo: true, reset: false); // pertama: V2 + V3 dummy

        var users = await CountAsync("Pengguna");
        var businesses = await CountAsync("Usaha");
        var products = await CountAsync("Produk");
        var orders = await CountAsync("Pesanan");
        var consumers = await CountAsync("ProfilKonsumen");
        Assert.True(users >= 12, $"akun demo V2+V3 (ditemukan {users})");
        Assert.Equal(2, consumers);

        // Transaksi baru yang dibuat pengguna di antara dua restart.
        using (var sp = Services(false, false))
        using (var db = sp.GetRequiredService<AppDbContext>())
        {
            db.Categories.Add(new Category { Name = "Kategori Buatan Pengguna" });
            await db.SaveChangesAsync();
        }

        SqliteConnection.ClearAllPools();
        for (var i = 0; i < 2; i++)
        {
            await InitAsync(seedDemo: true, reset: false); // restart normal berulang kali
        }

        Assert.Equal(users, await CountAsync("Pengguna"));
        Assert.Equal(businesses, await CountAsync("Usaha"));
        Assert.Equal(products, await CountAsync("Produk"));
        Assert.Equal(orders, await CountAsync("Pesanan"));
        Assert.Equal(consumers, await CountAsync("ProfilKonsumen"));
        await using var c = new SqliteConnection($"Data Source={DbFile};Mode=ReadOnly");
        await c.OpenAsync();
        await using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Kategori WHERE Nama='Kategori Buatan Pengguna'";
        Assert.Equal(1L, (long)(await cmd.ExecuteScalarAsync())!); // data pengguna tetap ada setelah restart
    }

    [Fact]
    public async Task F4_Reset_hanya_berjalan_melalui_pengaturan_eksplisit_dan_membuat_cadangan_lebih_dulu()
    {
        await InitAsync(seedDemo: false, reset: false);
        using (var sp = Services(false, false))
        using (var db = sp.GetRequiredService<AppDbContext>())
        {
            db.Categories.Add(new Category { Name = "Data Penting" });
            await db.SaveChangesAsync();
        }

        SqliteConnection.ClearAllPools();
        await InitAsync(seedDemo: false, reset: false); // tanpa reset: data tetap
        await using (var c1 = new SqliteConnection($"Data Source={DbFile};Mode=ReadOnly"))
        {
            await c1.OpenAsync();
            await using var cmd = c1.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Kategori WHERE Nama='Data Penting'";
            Assert.Equal(1L, (long)(await cmd.ExecuteScalarAsync())!);
        }

        Assert.Empty(Directory.GetFiles(_dir, "*.bak-*"));

        await InitAsync(seedDemo: false, reset: true); // reset eksplisit
        await using var c2 = new SqliteConnection($"Data Source={DbFile};Mode=ReadOnly");
        await c2.OpenAsync();
        await using var cmd2 = c2.CreateCommand();
        cmd2.CommandText = "SELECT COUNT(*) FROM Kategori WHERE Nama='Data Penting'";
        Assert.Equal(0L, (long)(await cmd2.ExecuteScalarAsync())!);
        Assert.Single(Directory.GetFiles(_dir, "*.bak-*")); // cadangan sebelum menghapus
    }

    [Fact]
    public async Task F7_Database_dari_skema_lain_misalnya_V2_ditolak_dengan_pesan_jelas_dan_tidak_diubah()
    {
        // Meniru file V2: tabel ada tetapi tidak ada penanda skema V3.
        await InitAsync(seedDemo: false, reset: false);
        await using (var c = new SqliteConnection($"Data Source={DbFile}"))
        {
            await c.OpenAsync();
            await using var cmd = c.CreateCommand();
            cmd.CommandText = $"DROP TABLE \"{DbSeeder.SchemaTable}\"";
            await cmd.ExecuteNonQueryAsync();
        }

        SqliteConnection.ClearAllPools();
        var rolesBefore = await CountAsync("Peran");
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => InitAsync(false, false));
        Assert.Contains("versi aplikasi yang lebih lama", ex.Message);
        Assert.Contains("platform-demo-v3.db", ex.Message);
        Assert.Equal(rolesBefore, await CountAsync("Peran"));

        // Versi skema yang berbeda juga ditolak.
        SqliteConnection.ClearAllPools();
        await using (var c = new SqliteConnection($"Data Source={DbFile}"))
        {
            await c.OpenAsync();
            await using var cmd = c.CreateCommand();
            cmd.CommandText = $"CREATE TABLE \"{DbSeeder.SchemaTable}\" (\"Kunci\" VARCHAR(40) NOT NULL PRIMARY KEY, \"Nilai\" VARCHAR(200) NOT NULL); INSERT INTO \"{DbSeeder.SchemaTable}\" VALUES ('VersiSkema','2')";
            await cmd.ExecuteNonQueryAsync();
        }

        SqliteConnection.ClearAllPools();
        var ex2 = await Assert.ThrowsAsync<InvalidOperationException>(() => InitAsync(false, false));
        Assert.Contains("versi 2", ex2.Message);
    }
}
