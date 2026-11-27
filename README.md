# YMH219-NotepadApp — Not Defteri

**Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi**

Notları bilgisayarda **kalıcı** olarak saklayan bir Windows Forms not defteri uygulaması. Notlar bir `Not` sınıfı ve `List<Not>` koleksiyonuyla yönetilir; `System.Text.Json` ile **serileştirilerek** bir JSON dosyasına yazılır ve uygulama açıldığında **otomatik geri yüklenir**. Uygulama kapatılıp açılsa bile notlar korunur.

## Projenin Amacı

Dosya işlemleri (File I/O) ve nesne serileştirme (serialization) konularını, form kontrolleri, sınıf/koleksiyon kullanımı ve hata yönetimiyle birlikte uygulamalı olarak göstermek.

## Kullanılan Teknolojiler / NuGet Paketleri

| Teknoloji | Kullanım |
|---|---|
| C# / .NET 10 (`net10.0-windows`) | Uygulama dili ve çalışma zamanı |
| Windows Forms | Arayüz (ListBox, TextBox, RichTextBox, MenuStrip, ToolStrip, StatusStrip, SaveFileDialog) |
| `System.IO` (`StreamReader` / `StreamWriter`, `File`, `Directory`) | Dosyaya yazma / dosyadan okuma, `.txt` dışa aktarma |
| `System.Text.Json` | `List<Not>` nesnelerini JSON'a serileştirme / JSON'dan geri yükleme |
| Visual Studio 2022+ | Geliştirme ortamı |

**NuGet paketi:** Harici bir NuGet paketi kullanılmamıştır. `System.Text.Json` .NET ile birlikte gelir.

## Kurulum ve Çalıştırma Adımları

**Gereksinimler:** Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download) ve (isteğe bağlı) Visual Studio 2022 veya üstü (".NET masaüstü geliştirme" iş yükü yüklü).

### Visual Studio ile
1. Depoyu klonlayın: `git clone https://github.com/<kullanici-adi>/YMH219-NotepadApp.git`
2. `YMH219-NotepadApp.sln` dosyasını Visual Studio'da açın.
3. `F5` (veya **Hata Ayıklamayı Başlat**) ile çalıştırın. NuGet geri yükleme otomatik yapılır.

### Komut satırı ile
```bash
git clone https://github.com/<kullanici-adi>/YMH219-NotepadApp.git
cd YMH219-NotepadApp
dotnet run --project NotepadApp
```

### Notların saklandığı yer
Notlar şu dosyada tutulur: `%AppData%\YMH219-NotepadApp\notlar.json`
(Tam yol, uygulamada **Dosya → Veri Dosyası Konumunu Göster** menüsünden görülebilir.)

## Uygulamanın Temel Özellikleri

- **Not ekleme:** Başlık + içerikten oluşan yeni not (Ctrl+N, Kaydet: Ctrl+S).
- **Listeleme:** Notlar, son düzenlenme tarihine göre sıralı olarak solda listelenir.
- **Düzenleme:** Listeden bir not seçilip düzenlenir ve kaydedilir.
- **Silme:** Onay penceresiyle kalıcı silme.
- **Kalıcı saklama:** Notlar JSON dosyasına serileştirilir; uygulama açılırken otomatik yüklenir. Ekleme, güncelleme ve silme sonrası dosya hemen güncellenir.
- **Tarih bilgisi:** Her notun **oluşturma** ve **son düzenleme** tarihi tutulur ve gösterilir.
- **`.txt` dışa aktarma:** Seçili not düz metin dosyası olarak dışa aktarılır (Dosya → Dışa Aktar).
- **Hata yönetimi:**
  - Not dosyası yoksa uygulama çökmeden boş listeyle başlar ve ilk kayıtta dosyayı oluşturur.
  - Dosya bozuksa/geçersiz JSON ise kullanıcı uyarılır, bozuk dosya `notlar.json.bozuk-<tarih>` adıyla yedeklenir ve temiz başlanır.
  - Okuma/yazma/erişim hataları (`IOException`, `UnauthorizedAccessException`) yakalanıp kullanıcıya bildirilir.
  - Kaydetme, önce geçici dosyaya yazıp sonra taşıyarak yapılır; yazma sırasında hata olsa bile eski dosya bozulmaz.
  - Boş başlıkla kaydetme engellenir; kaydedilmemiş değişiklik varken not değiştirme/kapatma durumunda kullanıcıya sorulur.
- **Kullanıcı geri bildirimi:** Durum çubuğu (son işlem, toplam not sayısı), onay ve uyarı pencereleri.

### İsteğe bağlı geliştirmeler (hepsi uygulandı)
- **Arama / filtreleme:** Başlık, kategori veya içerikte anlık arama.
- **Otomatik kaydetme:** Düzen → Otomatik Kaydet seçilirse, yazmayı bıraktıktan 2 saniye sonra kaydeder. Ayrıca ekleme/düzenleme/silme işlemlerinde dosya zaten anında güncellenir.
- **Kategori / etiket desteği:** Her nota isteğe bağlı kategori girilebilir; listede ve aramada kullanılır.
- **Zengin metin:** `RichTextBox` ile kalın / italik / altı çizili biçimlendirme; biçim, JSON içinde RTF olarak saklanır.

## Proje Yapısı

```
YMH219-NotepadApp/
├── YMH219-NotepadApp.sln
├── NotepadApp/
│   ├── NotepadApp.csproj
│   ├── Program.cs              # Giriş noktası
│   ├── MainForm.cs             # Arayüz ve olay işleyicileri
│   ├── Models/
│   │   └── Not.cs              # Not sınıfı (Id, Baslik, Icerik, IcerikRtf, Kategori, tarihler)
│   └── Services/
│       └── NotDeposu.cs        # List<Not>, JSON serileştirme, dosya okuma/yazma, hata yönetimi
├── docs/screenshots/           # README ekran görüntüleri
├── .gitignore
└── README.md
```

**Nesne tabanlı tasarım:** Veri modeli (`Not`), saklama/dosya mantığı (`NotDeposu`) ve arayüz (`MainForm`) ayrı sınıflardadır; dosya işlemleri form kodundan ayrılmıştır.

## Ekran Görüntüleri

<img width="991" height="652" alt="WhatsApp Image 2026-11-27 at 21 03 48" src="https://github.com/user-attachments/assets/6dbfac7c-1eae-46f5-910e-dae91f58938a" />


<img width="994" height="636" alt="WhatsApp Image 2026-11-27 at 21 03 48 (1)" src="https://github.com/user-attachments/assets/73e9f243-ef0f-49bd-b314-ae221951fce6" />


## Bilinen Sınırlamalar / Geliştirme Notları

- Yalnızca **Windows** üzerinde çalışır (Windows Forms).
- Notlar tek bir JSON dosyasında tutulur; çok sayıda ve çok büyük not için veritabanı (SQLite vb.) daha uygun olurdu.
- Aynı anda iki uygulama örneği açılırsa son kaydeden önceki değişikliklerin üzerine yazar (dosya kilitleme/birleştirme yoktur).
- Biçimlendirme yalnızca kalın / italik / altı çizili ile sınırlıdır; yazı tipi/renk seçimi yoktur.
- `.txt` dışa aktarmada biçimlendirme korunmaz (düz metin).
- Olası geliştirmeler: kategoriye göre filtre listesi, not içe aktarma, birim testleri, koyu tema.

## Öğrenci Bilgileri

- **Ad Soyad:** `Sıla Ağgül`
- **Öğrenci No:** `250541020`
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
