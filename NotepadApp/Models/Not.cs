namespace NotepadApp.Models;

/// <summary>
/// Tek bir notu temsil eden sınıf. JSON'a serileştirilen veri modeli budur.
/// </summary>
public class Not
{
    /// <summary>Notu benzersiz tanımlayan kimlik.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Not başlığı.</summary>
    public string Baslik { get; set; } = string.Empty;

    /// <summary>Notun düz metin içeriği (arama ve .txt dışa aktarma için).</summary>
    public string Icerik { get; set; } = string.Empty;

    /// <summary>Notun biçimlendirilmiş (RTF) içeriği. Kalın/italik gibi biçimleri korur.</summary>
    public string? IcerikRtf { get; set; }

    /// <summary>İsteğe bağlı kategori / etiket.</summary>
    public string Kategori { get; set; } = string.Empty;

    /// <summary>Notun ilk oluşturulma tarihi.</summary>
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    /// <summary>Notun son düzenlenme tarihi.</summary>
    public DateTime DuzenlemeTarihi { get; set; } = DateTime.Now;

    /// <summary>
    /// Notun başlığında, kategorisinde veya içeriğinde aranan metnin geçip geçmediğini döndürür.
    /// Boş arama metni her notla eşleşir.
    /// </summary>
    public bool Eslesir(string aranan)
    {
        if (string.IsNullOrWhiteSpace(aranan))
        {
            return true;
        }

        const StringComparison karsilastirma = StringComparison.CurrentCultureIgnoreCase;
        return Baslik.Contains(aranan, karsilastirma)
            || Kategori.Contains(aranan, karsilastirma)
            || Icerik.Contains(aranan, karsilastirma);
    }

    /// <summary>ListBox'ta gösterilecek metin.</summary>
    public override string ToString()
    {
        string baslik = string.IsNullOrWhiteSpace(Baslik) ? "(Başlıksız not)" : Baslik;
        return string.IsNullOrWhiteSpace(Kategori) ? baslik : $"{baslik}  [{Kategori}]";
    }
}
