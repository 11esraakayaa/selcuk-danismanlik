using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace SelcukOrtak
{
    // =====================================================================
    //  VERİTABANI KURULUMU (iki sunucunun ortak yardımcısı)
    //  "Veritabani:OtomatikKur" açıksa uygulama açılırken veritabanı yoksa
    //  SQL kurulum dosyasını çalıştırır (Docker'da ilk açılış için).
    //  Veritabanı zaten varsa hiçbir şeye dokunmaz.
    //  Dosyadaki "GO" satırları SSMS'teki gibi ayrı komut grubu sayılır.
    // =====================================================================
    public static class VeritabaniKurulumu
    {
        private static readonly Regex GoSatiri = new(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        public static async Task GerekirseKur(string baglanti, string sqlDosyasi, ILogger log, TimeSpan? bekleme = null)
        {
            var b = new SqlConnectionStringBuilder(baglanti);
            var vt = b.InitialCatalog;
            b.InitialCatalog = "master";

            // 1) Bağlantı: SQL Server konteyneri henüz hazır değilse belirli süre yeniden denenir
            var bitis = DateTime.UtcNow + (bekleme ?? TimeSpan.FromSeconds(120));
            SqlConnection bag;
            while (true)
            {
                bag = new SqlConnection(b.ConnectionString);
                try
                {
                    await bag.OpenAsync();
                    break;
                }
                catch (SqlException ex) when (DateTime.UtcNow < bitis)
                {
                    await bag.DisposeAsync();
                    log.LogWarning("SQL Server'a bağlanılamadı ({Mesaj}); 3 sn sonra yeniden denenecek.", ex.Message);
                    await Task.Delay(3000);
                }
            }

            await using (bag)
            {
                await using (var kontrol = new SqlCommand("SELECT DB_ID(@ad)", bag))
                {
                    kontrol.Parameters.AddWithValue("@ad", vt);
                    if (await kontrol.ExecuteScalarAsync() is not DBNull and not null)
                    {
                        log.LogInformation("Veritabanı {Vt} mevcut, kurulum atlandı.", vt);
                        return;
                    }
                }

                // 2) Kurulum: betik hatası yeniden denenmez; yarım kalan veritabanı silinir ki
                //    bir sonraki açılışta "mevcut" sanılıp atlanmasın
                log.LogInformation("Veritabanı {Vt} bulunamadı, {Dosya} çalıştırılıyor...", vt, Path.GetFileName(sqlDosyasi));
                var metin = await File.ReadAllTextAsync(sqlDosyasi, Encoding.UTF8);
                try
                {
                    foreach (var grup in GoSatiri.Split(metin).Where(g => !string.IsNullOrWhiteSpace(g)))
                    {
                        await using var komut = new SqlCommand(grup, bag) { CommandTimeout = 120 };
                        await komut.ExecuteNonQueryAsync();
                    }
                }
                catch (Exception ex)
                {
                    log.LogError(ex, "Veritabanı {Vt} kurulamadı; yarım kalan veritabanı siliniyor.", vt);
                    await using var temizle = new SqlCommand(
                        $"USE master; IF DB_ID(@ad) IS NOT NULL BEGIN ALTER DATABASE [{vt.Replace("]", "]]")}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{vt.Replace("]", "]]")}]; END", bag);
                    temizle.Parameters.AddWithValue("@ad", vt);
                    await temizle.ExecuteNonQueryAsync();
                    throw;
                }
                log.LogInformation("Veritabanı {Vt} kuruldu.", vt);
            }
        }
    }
}
