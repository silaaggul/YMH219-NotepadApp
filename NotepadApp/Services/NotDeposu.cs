using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using NotepadApp.Models;

namespace NotepadApp.Services;

/// <summary>Yükleme işleminin nasıl sonuçlandığını belirtir.</summary>
public enum YuklemeDurumu
{
    Basarili,
    DosyaYok,
    Bozuk,
    ErisimHatasi
}

/// <summary>Yükleme sonucu: durum ve kullanıcıya gösterilecek mesaj.</summary>
public record YuklemeSonucu(YuklemeDurumu Durum, string Mesaj);

/// <summary>
/// Notları List&lt;Not&gt; koleksiyonunda tutar ve JSON dosyasına serileştirerek kaydeder / dosyadan yükler.
/// Dosya işlemleri StreamReader / StreamWriter ile yapılır; hata durumları yakalanır.
/// </summary>
public class NotDeposu
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        // Türkçe karakterlerin (ş, ğ, ı ...) dosyada \u... şeklinde değil okunur yazılması için
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Notların saklandığı JSON dosyasının tam yolu.</summary>
    public string DosyaYolu { get; }

    /// <summary>Bellekteki not koleksiyonu.</summary>
    public List<Not> Notlar { get; private set; } = new();

    /// <param name="dosyaYolu">
    /// Verilmezse %AppData%\YMH219-NotepadApp\notlar.json kullanılır.
    /// </param>
    public NotDeposu(string? dosyaYolu = null)
    {
        DosyaYolu = dosyaYolu ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "YMH219-NotepadApp",
            "notlar.json");
    }

    /// <summary>
    /// Notları dosyadan okuyup deserialize eder. Dosya yoksa, bozuksa veya okunamıyorsa
    /// uygulama çökmez; boş liste ile devam edilir ve durum sonuçta bildirilir.
    /// </summary>
    public YuklemeSonucu Yukle()
    {
        if (!File.Exists(DosyaYolu))
        {
            Notlar = new List<Not>();
            return new YuklemeSonucu(
                YuklemeDurumu.DosyaYok,
                "Kayıtlı not dosyası bulunamadı. İlk kayıtta yeni bir dosya oluşturulacak.");
        }

        try
        {
            string json;
            using (var okuyucu = new StreamReader(DosyaYolu, Encoding.UTF8))
            {
                json = okuyucu.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                Notlar = new List<Not>();
                return new YuklemeSonucu(YuklemeDurumu.Basarili, "Not dosyası boş; yeni notlar eklenebilir.");
            }

            List<Not>? liste = JsonSerializer.Deserialize<List<Not>>(json, JsonAyarlari);
            Notlar = liste ?? new List<Not>();
            return new YuklemeSonucu(YuklemeDurumu.Basarili, $"{Notlar.Count} not yüklendi.");
        }
        catch (JsonException)
        {
            // Dosya bozuk: üzerine yazıp veri kaybetmemek için yedeğini alıp temiz başlıyoruz.
            Notlar = new List<Not>();
            string yedekAdi = DosyaYolu + ".bozuk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
            try
            {
                File.Move(DosyaYolu, yedekAdi);
                return new YuklemeSonucu(
                    YuklemeDurumu.Bozuk,
                    $"Not dosyası bozuk veya geçersiz biçimde. Dosya şu adla yedeklendi:\n{yedekAdi}\n\nBoş bir listeyle devam ediliyor.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new YuklemeSonucu(
                    YuklemeDurumu.Bozuk,
                    "Not dosyası bozuk veya geçersiz biçimde ve yedeklenemedi. Boş bir listeyle devam ediliyor.");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notlar = new List<Not>();
            return new YuklemeSonucu(
                YuklemeDurumu.ErisimHatasi,
                $"Not dosyası okunamadı: {ex.Message}");
        }
    }

    /// <summary>
    /// Notları JSON olarak serileştirip dosyaya yazar. Önce geçici dosyaya yazılır, sonra
    /// asıl dosyanın yerine taşınır; böylece yazma sırasında hata olsa bile eski dosya bozulmaz.
    /// </summary>
    /// <returns>Başarılıysa true; aksi halde false ve <paramref name="hata"/> dolu.</returns>
    public bool Kaydet(out string hata)
    {
        hata = string.Empty;
        string geciciYol = DosyaYolu + ".tmp";

        try
        {
            string? klasor = Path.GetDirectoryName(DosyaYolu);
            if (!string.IsNullOrEmpty(klasor))
            {
                Directory.CreateDirectory(klasor);
            }

            string json = JsonSerializer.Serialize(Notlar, JsonAyarlari);
            using (var yazici = new StreamWriter(geciciYol, false, new UTF8Encoding(false)))
            {
                yazici.Write(json);
            }

            File.Move(geciciYol, DosyaYolu, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            hata = ex.Message;
            return false;
        }
    }

    /// <summary>Notu düz metin (.txt) olarak dışa aktarır.</summary>
    /// <returns>Başarılıysa true; aksi halde false ve <paramref name="hata"/> dolu.</returns>
    public bool DisaAktarTxt(Not kayit, string hedefYol, out string hata)
    {
        hata = string.Empty;

        try
        {
            using var yazici = new StreamWriter(hedefYol, false, new UTF8Encoding(true));
            yazici.WriteLine(string.IsNullOrWhiteSpace(kayit.Baslik) ? "(Başlıksız not)" : kayit.Baslik);
            yazici.WriteLine(new string('-', 40));
            if (!string.IsNullOrWhiteSpace(kayit.Kategori))
            {
                yazici.WriteLine($"Kategori: {kayit.Kategori}");
            }
            yazici.WriteLine($"Oluşturma tarihi: {kayit.OlusturmaTarihi:dd.MM.yyyy HH:mm}");
            yazici.WriteLine($"Son düzenleme   : {kayit.DuzenlemeTarihi:dd.MM.yyyy HH:mm}");
            yazici.WriteLine();
            yazici.Write(kayit.Icerik);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            hata = ex.Message;
            return false;
        }
    }
}
