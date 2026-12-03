using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Platform.Web.Modules.BusinessProfile.Domain;
using Platform.Web.Modules.Consumers.Domain;
using Platform.Web.Modules.Delivery.Contracts;
using Platform.Web.Modules.Orders.Domain;
using Platform.Web.Modules.Rescue.Domain;
using Platform.Web.Modules.Sales.Domain;
using Platform.Web.Modules.Stock.Domain;

namespace Platform.Web.Data;

internal static class SkemaIndonesia
{
    public static readonly IReadOnlyDictionary<string, string> Tabel = new Dictionary<string, string>
    {
        ["AuditLogs"] = "RiwayatAudit",
        ["BusinessTypes"] = "JenisUsaha",
        ["Categories"] = "Kategori",
        ["ConsumerOrders"] = "PesananKonsumen",
        ["ConsumerProfiles"] = "ProfilKonsumen",
        ["ConsumerPromos"] = "PromoKonsumen",
        ["DeliveryOptions"] = "OpsiPengiriman",
        ["Expenses"] = "Pengeluaran",
        ["Orders"] = "Pesanan",
        ["Purchases"] = "Pembelian",
        ["RescueBundles"] = "PaketPenyelamatan",
        ["RescueOffers"] = "PenawaranPaket",
        ["Roles"] = "Peran",
        ["Sales"] = "Penjualan",
        ["StockReservations"] = "ReservasiStok",
        ["Businesses"] = "Usaha",
        ["Products"] = "Produk",
        ["ConsumerOrderEvents"] = "RiwayatPesananKonsumen",
        ["ConsumerOrderItems"] = "RincianPesananKonsumen",
        ["Payments"] = "Pembayaran",
        ["OrderEvents"] = "RiwayatPesanan",
        ["OrderItems"] = "RincianPesanan",
        ["RescueBundleItems"] = "IsiPaketPenyelamatan",
        ["Users"] = "Pengguna",
        ["Inventories"] = "Persediaan",
        ["ProductUnits"] = "SatuanProduk",
        ["PurchaseItems"] = "RincianPembelian",
        ["SaleItems"] = "RincianPenjualan",
        ["StockBatches"] = "KelompokStok",
        ["InventoryMovements"] = "MutasiStok",
    };

    private static readonly Dictionary<string, string> Kolom = new()
    {
        ["Action"] = "Aksi",
        ["Address"] = "Alamat",
        ["Amount"] = "Jumlah",
        ["At"] = "Waktu",
        ["AvgCostBase"] = "ModalRataRataPerSatuanDasar",
        ["BalanceAfter"] = "SaldoSesudah",
        ["BaseUnitName"] = "NamaSatuanDasar",
        ["BatchId"] = "IdKelompokStok",
        ["BundleId"] = "IdPaket",
        ["BundleName"] = "NamaPaket",
        ["BundleQty"] = "JumlahPaket",
        ["BundleTitle"] = "JudulPaket",
        ["BusinessId"] = "IdUsaha",
        ["BusinessTypeId"] = "IdJenisUsaha",
        ["BuyerBusinessId"] = "IdUsahaPembeli",
        ["BuyerName"] = "NamaPembeli",
        ["Category"] = "Kategori",
        ["CategoryId"] = "IdKategori",
        ["ClosedAt"] = "WaktuDitutup",
        ["Code"] = "Kode",
        ["CompletedAt"] = "WaktuSelesai",
        ["ConsumerName"] = "NamaKonsumen",
        ["ConsumerOrderId"] = "IdPesananKonsumen",
        ["ConsumerPhone"] = "TeleponKonsumen",
        ["ConsumerUserId"] = "IdPenggunaKonsumen",
        ["ConversionSnapshot"] = "KonversiSaatTransaksi",
        ["ConversionToBase"] = "KonversiKeSatuanDasar",
        ["CostPerBase"] = "ModalPerSatuanDasar",
        ["CostTotal"] = "TotalModal",
        ["CreatedAt"] = "WaktuDibuat",
        ["CreatedByUserId"] = "IdPenggunaPembuat",
        ["Date"] = "Tanggal",
        ["DeliveryAddress"] = "AlamatPengiriman",
        ["DeliveryDistanceKm"] = "JarakPengirimanKm",
        ["DeliveryFee"] = "BiayaPengiriman",
        ["DeliveryInfo"] = "InformasiPengiriman",
        ["Description"] = "Deskripsi",
        ["Detail"] = "Rincian",
        ["DiscountPercent"] = "PersenDiskon",
        ["Email"] = "Surel",
        ["EndedAt"] = "WaktuDiakhiri",
        ["EntityId"] = "IdEntitas",
        ["EntityType"] = "JenisEntitas",
        ["ExpiresAt"] = "WaktuKedaluwarsa",
        ["ExpiryDate"] = "TanggalKedaluwarsa",
        ["ExpirySnapshot"] = "KedaluwarsaSaatTransaksi",
        ["FailureReason"] = "AlasanKegagalan",
        ["FeePerKm"] = "BiayaPerKm",
        ["FreeKm"] = "JarakGratisKm",
        ["FullName"] = "NamaLengkap",
        ["Fulfillment"] = "CaraPemenuhan",
        ["IdempotencyKey"] = "KunciIdempotensi",
        ["ImagePath"] = "LokasiGambar",
        ["InventoryId"] = "IdPersediaan",
        ["IsActive"] = "Aktif",
        ["IsBase"] = "SatuanDasar",
        ["IsEnded"] = "SudahBerakhir",
        ["IsPrivate"] = "Privat",
        ["IsPromo"] = "SedangPromo",
        ["LastLoginAt"] = "WaktuMasukTerakhir",
        ["LastPurchaseAt"] = "WaktuPembelianTerakhir",
        ["Latitude"] = "Lintang",
        ["Longitude"] = "Bujur",
        ["LotNumber"] = "NomorLot",
        ["MarketRole"] = "PeranPasar",
        ["MaxDistanceKm"] = "JarakMaksimumKm",
        ["Message"] = "Pesan",
        ["Method"] = "Metode",
        ["MinOrderAmount"] = "NilaiPesananMinimum",
        ["MinStockBase"] = "StokMinimumSatuanDasar",
        ["MoqBase"] = "JumlahPesananMinimum",
        ["Name"] = "Nama",
        ["NormalPrice"] = "HargaNormal",
        ["NormalSubtotal"] = "SubtotalNormal",
        ["NormalUnitPriceBase"] = "HargaNormalPerSatuanDasar",
        ["Note"] = "Catatan",
        ["Number"] = "Nomor",
        ["OffersDelivery"] = "MelayaniPengiriman",
        ["OffersPickup"] = "MelayaniPengambilan",
        ["OperationKey"] = "KunciOperasi",
        ["OrderId"] = "IdPesanan",
        ["PaidAmount"] = "JumlahDibayar",
        ["PaidAt"] = "WaktuDibayar",
        ["PasswordHash"] = "HashKataSandi",
        ["PaymentMethod"] = "MetodePembayaran",
        ["PaymentStatus"] = "StatusPembayaran",
        ["Phone"] = "Telepon",
        ["PickupInfo"] = "InformasiPengambilan",
        ["Price"] = "Harga",
        ["ProductId"] = "IdProduk",
        ["ProductName"] = "NamaProduk",
        ["ProductSku"] = "SkuProduk",
        ["ProductionDate"] = "TanggalProduksi",
        ["PromoPercent"] = "PersenPromo",
        ["PurchaseId"] = "IdPembelian",
        ["PurchasedAt"] = "WaktuPembelian",
        ["QtyBase"] = "JumlahSatuanDasar",
        ["QtyBaseSigned"] = "PerubahanSatuanDasar",
        ["QtyPack"] = "JumlahKemasan",
        ["QtyReceivedBase"] = "JumlahDiterimaSatuanDasar",
        ["QtyRemainingBase"] = "SisaSatuanDasar",
        ["Reason"] = "Alasan",
        ["ReceivedAt"] = "WaktuDiterima",
        ["RefId"] = "IdReferensi",
        ["RefItemId"] = "IdRincianReferensi",
        ["RefType"] = "JenisReferensi",
        ["Reference"] = "Referensi",
        ["RegularUnitPrice"] = "HargaSatuanNormal",
        ["RejectReason"] = "AlasanPenolakan",
        ["ReservedBase"] = "CadanganSatuanDasar",
        ["RespondedAt"] = "WaktuDitanggapi",
        ["RoleId"] = "IdPeran",
        ["SaleId"] = "IdPenjualan",
        ["SellerBusinessId"] = "IdUsahaPenjual",
        ["SellerName"] = "NamaPenjual",
        ["SellerUnitCost"] = "ModalSatuanPenjual",
        ["SellingPriceBase"] = "HargaJualPerSatuanDasar",
        ["ShareSalesData"] = "BagikanDataPenjualan",
        ["SoldAt"] = "WaktuPenjualan",
        ["Source"] = "Sumber",
        ["SourceBatchId"] = "IdKelompokStokAsal",
        ["SourceId"] = "IdSumber",
        ["SourceProductId"] = "IdProdukAsal",
        ["SourceRef"] = "ReferensiSumber",
        ["SourceType"] = "JenisSumber",
        ["SuccessfulConsumerOrderId"] = "IdPesananKonsumenBerhasil",
        ["SuggestedBundles"] = "JumlahPaketDisarankan",
        ["SupplierName"] = "NamaPemasok",
        ["Title"] = "Judul",
        ["TotalAmount"] = "JumlahTotal",
        ["Type"] = "Jenis",
        ["UnitCost"] = "ModalSatuan",
        ["UnitName"] = "NamaSatuan",
        ["UnitPrice"] = "HargaSatuan",
        ["UnitPricePack"] = "HargaPerKemasan",
        ["UnitsSnapshot"] = "SatuanSaatTransaksi",
        ["UpdatedAt"] = "WaktuDiperbarui",
        ["UserId"] = "IdPengguna",
        ["ValidUntil"] = "BerlakuSampai",
        ["VerificationStatus"] = "StatusVerifikasi",
        ["Version"] = "Versi",
        ["WholesalePrice"] = "HargaGrosir",
        ["WithinDays"] = "BatasHari",
    };

    // Kamus per tipe menjaga arti kode yang sama pada domain yang berbeda.
    private static readonly Dictionary<Type, KamusKode> KodeEnum = new()
    {
        [typeof(OrderStatus)] = new(
            ("Pending", "Menunggu"),
            ("Accepted", "Diterima"),
            ("Preparing", "Disiapkan"),
            ("Ready", "Siap"),
            ("Delivered", "Dikirim"),
            ("PickedUp", "Diambil"),
            ("Completed", "Selesai"),
            ("Rejected", "Ditolak"),
            ("Cancelled", "Dibatalkan")),
        [typeof(FulfillmentType)] = new(
            ("Delivery", "Pengiriman"),
            ("Pickup", "Pengambilan")),
        [typeof(PaymentMethod)] = new(
            ("CashOnPickup", "TunaiSaatDiambil"),
            ("CashOnDelivery", "TunaiSaatDiantar"),
            ("DemoSimulation", "SimulasiDemo")),
        [typeof(PaymentStatus)] = new(
            ("Pending", "Menunggu"),
            ("Success", "Berhasil"),
            ("Failed", "Gagal"),
            ("Cancelled", "Dibatalkan"),
            ("Refunded", "Dikembalikan")),
        [typeof(OrderPaymentStatus)] = new(
            ("Unpaid", "BelumLunas"),
            ("Pending", "Menunggu"),
            ("Paid", "Lunas"),
            ("Failed", "Gagal"),
            ("Cancelled", "Dibatalkan"),
            ("Refunded", "Dikembalikan")),
        [typeof(MarketRole)] = new(
            ("Retail", "Eceran"),
            ("Wholesale", "Grosir"),
            ("Agriculture", "Pertanian"),
            ("Livestock", "Peternakan")),
        [typeof(VerificationStatus)] = new(
            ("Pending", "Menunggu"),
            ("Verified", "Terverifikasi"),
            ("Rejected", "Ditolak")),
        [typeof(OfferStatus)] = new(
            ("Sent", "Terkirim"),
            ("Accepted", "Diterima"),
            ("Declined", "Ditolak"),
            ("Withdrawn", "Ditarik")),
        [typeof(SaleStatus)] = new(
            ("Confirmed", "Dikonfirmasi"),
            ("Voided", "Dibatalkan")),
        [typeof(MovementType)] = new(
            ("PurchaseIn", "PembelianMasuk"),
            ("ManualIn", "MasukManual"),
            ("SaleOut", "PenjualanKeluar"),
            ("CorrectionOut", "KoreksiKeluar"),
            ("DamagedOut", "KeluarRusak"),
            ("ExpiredOut", "KeluarKedaluwarsa"),
            ("OtherOut", "KeluarLainnya"),
            ("OrderOut", "PesananKeluar"),
            ("OrderReturnIn", "PengembalianPesanan"),
            ("ProductionIn", "ProduksiMasuk"),
            ("LivestockSaleOut", "PenjualanTernakKeluar")),
        [typeof(ReservationStatus)] = new(
            ("Active", "Aktif"),
            ("Released", "Dilepas"),
            ("Consumed", "Terpakai")),
    };

    private static readonly Dictionary<(string Tabel, string Kolom), KamusKode> KodeTeks = new()
    {
        [("AuditLogs", "EntityType")] = new(
            ("AppUser", "Pengguna"),
            ("Business", "Usaha"),
            ("Product", "Produk"),
            ("Purchase", "Pembelian"),
            ("DeliveryOption", "OpsiPengiriman"),
            ("Order", "Pesanan"),
            ("Expense", "Pengeluaran"),
            ("Sale", "Penjualan"),
            ("RescueBundle", "PaketPenyelamatan"),
            ("RescueOffer", "PenawaranPaket"),
            ("ConsumerOrder", "PesananKonsumen"),
            ("Payment", "Pembayaran"),
            ("Category", "Kategori"),
            ("StockBatch", "KelompokStok")),
        [("AuditLogs", "Action")] = new(
            ("AUTH_LOGIN", "AUTENTIKASI_MASUK"),
            ("AUTH_LOGIN_FAILED", "AUTENTIKASI_MASUK_GAGAL"),
            ("AUTH_LOGIN_BLOCKED", "AUTENTIKASI_MASUK_DIBLOKIR"),
            ("AUTH_USER_CREATED", "AUTENTIKASI_PENGGUNA_DIBUAT"),
            ("BUSINESS_REGISTERED", "USAHA_DIDAFTARKAN"),
            ("BUSINESS_UPDATED", "USAHA_DIPERBARUI"),
            ("BUSINESS_VERIFIED", "USAHA_DIVERIFIKASI"),
            ("BUSINESS_UNVERIFIED", "USAHA_BELUM_DIVERIFIKASI"),
            ("BUSINESS_REJECTED", "USAHA_DITOLAK"),
            ("BUSINESS_ACTIVATED", "USAHA_DIAKTIFKAN"),
            ("BUSINESS_DEACTIVATED", "USAHA_DINONAKTIFKAN"),
            ("USER_ACTIVATED", "PENGGUNA_DIAKTIFKAN"),
            ("USER_DEACTIVATED", "PENGGUNA_DINONAKTIFKAN"),
            ("EXPENSE_ADDED", "PENGELUARAN_DITAMBAHKAN"),
            ("EXPENSE_DELETED", "PENGELUARAN_DIHAPUS"),
            ("PRODUCT_CREATED", "PRODUK_DIBUAT"),
            ("PRODUCT_UPDATED", "PRODUK_DIPERBARUI"),
            ("PRODUCT_ACTIVATED", "PRODUK_DIAKTIFKAN"),
            ("PRODUCT_DEACTIVATED", "PRODUK_DINONAKTIFKAN"),
            ("CATEGORY_ADDED", "KATEGORI_DITAMBAHKAN"),
            ("CATEGORY_RENAMED", "KATEGORI_DIGANTI_NAMA"),
            ("DELIVERY_OPTIONS_SAVED", "OPSI_PENGIRIMAN_DISIMPAN"),
            ("INVENTORY_PRICE_SET", "HARGA_PERSEDIAAN_DIATUR"),
            ("PURCHASE_RECORDED", "PEMBELIAN_DICATAT"),
            ("PURCHASE_FROM_ORDER", "PEMBELIAN_DARI_PESANAN"),
            ("SALE_CONFIRMED", "PENJUALAN_DIKONFIRMASI"),
            ("SALE_FROM_CONSUMER_ORDER", "PENJUALAN_DARI_PESANAN_KONSUMEN"),
            ("LIVESTOCK_SALE_CREATED", "PENJUALAN_TERNAK_DIBUAT"),
            ("ORDER_CREATED", "PESANAN_DIBUAT"),
            ("CONSUMER_ORDER_CREATED", "PESANAN_KONSUMEN_DIBUAT"),
            ("PAYMENT_DEMO_FAILED", "PEMBAYARAN_DEMO_GAGAL"),
            ("PAYMENT_DEMO_SUCCESS", "PEMBAYARAN_DEMO_BERHASIL"),
            ("CONSUMER_REGISTERED", "KONSUMEN_DIDAFTARKAN"),
            ("CONSUMER_PROFILE_UPDATED", "PROFIL_KONSUMEN_DIPERBARUI"),
            ("CONSUMER_PROMO_REMOVED", "PROMO_KONSUMEN_DIHAPUS"),
            ("CONSUMER_PROMO_SET", "PROMO_KONSUMEN_DIATUR"),
            ("STOCK_EXPIRY_TAGGED", "KEDALUWARSA_STOK_DITANDAI"),
            ("STOCK_WRITE_OFF", "STOK_DIHAPUSBUKUKAN"),
            ("BUNDLE_CREATED", "PAKET_DIBUAT"),
            ("BUNDLE_ENDED", "PAKET_DIAKHIRI"),
            ("OFFER_WITHDRAWN", "PENAWARAN_DITARIK"),
            ("OFFER_DECLINED", "PENAWARAN_DITOLAK"),
            ("OFFER_ACCEPTED", "PENAWARAN_DITERIMA"),
            ("ORDER_ACCEPT", "PESANAN_DITERIMA"),
            ("ORDER_REJECT", "PESANAN_DITOLAK"),
            ("ORDER_PREPARE", "PESANAN_DISIAPKAN"),
            ("ORDER_MARKREADY", "PESANAN_SIAP"),
            ("ORDER_HANDOVER", "PESANAN_DISERAHKAN"),
            ("ORDER_SELLERCANCEL", "PESANAN_DIBATALKAN_PENJUAL"),
            ("ORDER_BUYERCANCEL", "PESANAN_DIBATALKAN_PEMBELI"),
            ("ORDER_CONFIRMRECEIVED", "PESANAN_PENERIMAAN_DIKONFIRMASI"),
            ("CONSUMER_ORDER_ACCEPT", "PESANAN_KONSUMEN_DITERIMA"),
            ("CONSUMER_ORDER_REJECT", "PESANAN_KONSUMEN_DITOLAK"),
            ("CONSUMER_ORDER_PREPARE", "PESANAN_KONSUMEN_DISIAPKAN"),
            ("CONSUMER_ORDER_MARKREADY", "PESANAN_KONSUMEN_SIAP"),
            ("CONSUMER_ORDER_HANDOVER", "PESANAN_KONSUMEN_DISERAHKAN"),
            ("CONSUMER_ORDER_SELLERCANCEL", "PESANAN_KONSUMEN_DIBATALKAN_PENJUAL"),
            ("CONSUMER_ORDER_BUYERCANCEL", "PESANAN_KONSUMEN_DIBATALKAN_PEMBELI"),
            ("CONSUMER_ORDER_CONFIRMRECEIVED", "PESANAN_KONSUMEN_PENERIMAAN_DIKONFIRMASI")),
        [("Roles", "Name")] = new(
            ("GROSSIER", "GROSIR"),
            ("RETAIL", "PENGECER"),
            ("LIVESTOCK", "PETERNAK"),
            ("CONSUMER", "KONSUMEN"),
            ("AGRICULTURE", "PERTANIAN")),
        [("BusinessTypes", "Code")] = new(
            ("GROCERY", "SEMBAKO"),
            ("CLOTHING", "PAKAIAN"),
            ("ELECTRONICS", "ELEKTRONIK"),
            ("OTHER", "LAINNYA")),
        [("Sales", "PaymentMethod")] = new(
            ("CASH", "TUNAI")),
        [("Sales", "SourceType")] = new(
            ("CONSUMER_ORDER", "PESANAN_KONSUMEN")),
        [("Purchases", "Source")] = new(
            ("ORDER", "PESANAN")),
        [("StockReservations", "RefType")] = new(
            ("ORDER", "PESANAN"),
            ("CORDER", "PESANAN_ECER")),
        [("InventoryMovements", "RefType")] = new(
            ("Order", "Pesanan"),
            ("ConsumerOrder", "PesananKonsumen"),
            ("Purchase", "Pembelian"),
            ("Sale", "Penjualan"),
            ("Batch", "KelompokStok"),
            ("Adjustment", "Penyesuaian"),
            ("Production", "Produksi"),
            ("LivestockSale", "PenjualanTernak")),
    };

    internal static KamusKode? Kode(string tabelLama, string properti, Type tipe) =>
        KodeEnum.GetValueOrDefault(tipe) ?? KodeTeks.GetValueOrDefault((tabelLama, properti));

    internal static KamusKode ReferensiStok => KodeTeks[("InventoryMovements", "RefType")];

    internal static void Terapkan(ModelBuilder model)
    {
        foreach (var entitas in model.Model.GetEntityTypes())
        {
            var lama = entitas.GetTableName()!;
            if (!Tabel.TryGetValue(lama, out var nama)) continue;
            entitas.SetTableName(nama);
            foreach (var properti in entitas.GetProperties())
            {
                properti.SetColumnName(Kolom.GetValueOrDefault(properti.Name, properti.Name));
                var kamus = Kode(lama, properti.Name, properti.ClrType);
                if (kamus is null) continue;

                var teks = new ValueConverter<string, string>(v => kamus.Simpan(v), v => kamus.Baca(v));
                var konverter = properti.GetValueConverter();
                if (properti.ClrType.IsEnum && konverter is null)
                {
                    konverter = (ValueConverter)Activator.CreateInstance(
                        typeof(EnumToStringConverter<>).MakeGenericType(properti.ClrType), new object?[] { null })!;
                }
                properti.SetProviderClrType(null);
                properti.SetValueConverter(konverter?.ComposeWith(teks) ?? teks);
            }
        }
    }
}

internal sealed class KamusKode(params (string Lama, string Baru)[] pasangan)
{
    public IReadOnlyDictionary<string, string> Terjemahan { get; } = pasangan.ToDictionary(p => p.Lama, p => p.Baru);
    private readonly Dictionary<string, string> _asal = pasangan.ToDictionary(p => p.Baru, p => p.Lama);

    public string Simpan(string nilai) => Terjemahan.TryGetValue(nilai, out var baru) ? baru : nilai;
    public string Baca(string nilai) => _asal.GetValueOrDefault(nilai, nilai);
}
