using NotepadApp.Models;
using NotepadApp.Services;

namespace NotepadApp;

/// <summary>
/// Not Defteri ana penceresi: not ekleme, listeleme, düzenleme, silme, arama,
/// .txt dışa aktarma ve JSON'a kalıcı kaydetme işlemlerini sunar.
/// </summary>
public class MainForm : Form
{
    private readonly NotDeposu _depo = new();

    // Düzenleyicide şu an gösterilen kayıtlı not. null ise "yeni not" modundayız.
    private Not? _seciliNot;
    private bool _degisti;      // Düzenleyicide kaydedilmemiş değişiklik var mı?
    private bool _yukleniyor;   // Kod ile arayüz güncellenirken olay tetiklenmesini engeller

    // ---- Arayüz kontrolleri ----
    private readonly MenuStrip _menu = new();
    private readonly ToolStrip _araCubugu = new();
    private readonly StatusStrip _durumCubugu = new();
    private readonly ToolStripStatusLabel _lblDurum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _lblSayi = new();
    private readonly SplitContainer _bolme = new();
    private readonly TextBox _txtAra = new();
    private readonly ListBox _lstNotlar = new();
    private readonly TextBox _txtBaslik = new();
    private readonly TextBox _txtKategori = new();
    private readonly Label _lblTarih = new();
    private readonly RichTextBox _rtbIcerik = new();
    private readonly ToolStripMenuItem _mnuOtomatikKaydet = new("&Otomatik Kaydet");
    private readonly ToolStripButton _btnSil = new("Sil");
    private readonly ToolStripMenuItem _mnuSil = new("Notu &Sil");
    private readonly System.Windows.Forms.Timer _otomatikKaydetZamanlayici = new() { Interval = 2000 };

    public MainForm()
    {
        ArayuzuOlustur();
        Load += MainForm_Load;
        FormClosing += MainForm_FormClosing;
    }

    // =====================================================================
    //  Arayüz oluşturma
    // =====================================================================

    private void ArayuzuOlustur()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Not Defteri — YMH 219";
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 620);
        MinimumSize = new Size(800, 500);

        MenuyuOlustur();
        AraCubuguOlustur();

        // Durum çubuğu
        _durumCubugu.Items.Add(_lblDurum);
        _durumCubugu.Items.Add(_lblSayi);

        // Sol / sağ bölme
        _bolme.Dock = DockStyle.Fill;
        _bolme.FixedPanel = FixedPanel.Panel1;

        SolPaneliOlustur();
        SagPaneliOlustur();

        // Dock sırası: önce Fill, sonra kenarlara yaslananlar (eklenme sırasının tersi önceliklidir)
        Controls.Add(_bolme);
        Controls.Add(_araCubugu);
        Controls.Add(_menu);
        Controls.Add(_durumCubugu);
        MainMenuStrip = _menu;

        _otomatikKaydetZamanlayici.Tick += OtomatikKaydetZamanlayici_Tick;
    }

    private void MenuyuOlustur()
    {
        var mnuDosya = new ToolStripMenuItem("&Dosya");
        var mnuYeni = new ToolStripMenuItem("&Yeni Not", null, (_, _) => YeniNot()) { ShortcutKeys = Keys.Control | Keys.N };
        var mnuKaydet = new ToolStripMenuItem("&Kaydet", null, (_, _) => NotuKaydet()) { ShortcutKeys = Keys.Control | Keys.S };
        var mnuYukle = new ToolStripMenuItem("Dosyadan Yeniden &Yükle", null, (_, _) => YenidenYukle());
        var mnuDisaAktar = new ToolStripMenuItem("&Dışa Aktar (.txt)...", null, (_, _) => DisaAktar()) { ShortcutKeys = Keys.Control | Keys.Shift | Keys.E };
        var mnuVeriKlasoru = new ToolStripMenuItem("Veri Dosyası &Konumunu Göster", null, (_, _) => VeriKonumunuGoster());
        var mnuCikis = new ToolStripMenuItem("&Çıkış", null, (_, _) => Close());

        mnuDosya.DropDownItems.AddRange(new ToolStripItem[]
        {
            mnuYeni, mnuKaydet, mnuYukle, new ToolStripSeparator(),
            mnuDisaAktar, mnuVeriKlasoru, new ToolStripSeparator(), mnuCikis
        });

        var mnuDuzen = new ToolStripMenuItem("D&üzen");
        _mnuSil.Click += (_, _) => NotuSil();
        _mnuSil.ShortcutKeys = Keys.Control | Keys.D;
        var mnuKalin = new ToolStripMenuItem("&Kalın", null, (_, _) => StilDegistir(FontStyle.Bold)) { ShortcutKeyDisplayString = "Ctrl+B" };
        var mnuItalik = new ToolStripMenuItem("&İtalik", null, (_, _) => StilDegistir(FontStyle.Italic)) { ShortcutKeyDisplayString = "Ctrl+I" };
        var mnuAltCizili = new ToolStripMenuItem("&Altı Çizili", null, (_, _) => StilDegistir(FontStyle.Underline)) { ShortcutKeyDisplayString = "Ctrl+U" };
        _mnuOtomatikKaydet.CheckOnClick = true;
        _mnuOtomatikKaydet.CheckedChanged += (_, _) =>
            Durum(_mnuOtomatikKaydet.Checked ? "Otomatik kaydetme açık." : "Otomatik kaydetme kapalı.");

        mnuDuzen.DropDownItems.AddRange(new ToolStripItem[]
        {
            _mnuSil, new ToolStripSeparator(), mnuKalin, mnuItalik, mnuAltCizili,
            new ToolStripSeparator(), _mnuOtomatikKaydet
        });

        var mnuYardim = new ToolStripMenuItem("&Yardım");
        mnuYardim.DropDownItems.Add(new ToolStripMenuItem("&Hakkında", null, (_, _) => Hakkinda()));

        _menu.Items.AddRange(new ToolStripItem[] { mnuDosya, mnuDuzen, mnuYardim });
    }

    private void AraCubuguOlustur()
    {
        _araCubugu.GripStyle = ToolStripGripStyle.Hidden;
        _araCubugu.Items.Add(new ToolStripButton("Yeni", null, (_, _) => YeniNot()));
        _araCubugu.Items.Add(new ToolStripButton("Kaydet", null, (_, _) => NotuKaydet()));
        _btnSil.Click += (_, _) => NotuSil();
        _araCubugu.Items.Add(_btnSil);
        _araCubugu.Items.Add(new ToolStripButton("Dışa Aktar (.txt)", null, (_, _) => DisaAktar()));
        _araCubugu.Items.Add(new ToolStripSeparator());
        _araCubugu.Items.Add(new ToolStripButton("K", null, (_, _) => StilDegistir(FontStyle.Bold))
        {
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ToolTipText = "Kalın (Ctrl+B)"
        });
        _araCubugu.Items.Add(new ToolStripButton("İ", null, (_, _) => StilDegistir(FontStyle.Italic))
        {
            Font = new Font("Segoe UI", 10F, FontStyle.Italic),
            ToolTipText = "İtalik (Ctrl+I)"
        });
        _araCubugu.Items.Add(new ToolStripButton("A", null, (_, _) => StilDegistir(FontStyle.Underline))
        {
            Font = new Font("Segoe UI", 10F, FontStyle.Underline),
            ToolTipText = "Altı çizili (Ctrl+U)"
        });
    }

    private void SolPaneliOlustur()
    {
        _txtAra.Dock = DockStyle.Top;
        _txtAra.PlaceholderText = "Başlık, kategori veya içerikte ara...";
        _txtAra.TextChanged += (_, _) => ListeyiYenile(_seciliNot?.Id);

        _lstNotlar.Dock = DockStyle.Fill;
        _lstNotlar.IntegralHeight = false;
        _lstNotlar.SelectedIndexChanged += LstNotlar_SelectedIndexChanged;

        var lblListe = new Label
        {
            Text = "Notlarım",
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Padding = new Padding(0, 6, 0, 4),
            AutoSize = true
        };

        // Dock: Fill olan en önce eklenir, üstte duranlar sonra
        _bolme.Panel1.Padding = new Padding(8);
        _bolme.Panel1.Controls.Add(_lstNotlar);
        _bolme.Panel1.Controls.Add(_txtAra);
        _bolme.Panel1.Controls.Add(lblListe);
    }

    private void SagPaneliOlustur()
    {
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(8)
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 6; i++)
        {
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _txtBaslik.Dock = DockStyle.Fill;
        _txtBaslik.MaxLength = 150;
        _txtKategori.Dock = DockStyle.Fill;
        _txtKategori.MaxLength = 50;
        _txtKategori.PlaceholderText = "İsteğe bağlı (ör. Ders, Kişisel, İş)";

        _lblTarih.Dock = DockStyle.Fill;
        _lblTarih.AutoSize = true;
        _lblTarih.ForeColor = SystemColors.GrayText;
        _lblTarih.Padding = new Padding(0, 6, 0, 6);

        _rtbIcerik.Dock = DockStyle.Fill;
        _rtbIcerik.AcceptsTab = true;
        _rtbIcerik.DetectUrls = false;
        _rtbIcerik.HideSelection = false;

        _txtBaslik.TextChanged += DegisiklikOlayi;
        _txtKategori.TextChanged += DegisiklikOlayi;
        _rtbIcerik.TextChanged += DegisiklikOlayi;
        _rtbIcerik.KeyDown += (_, e) =>
        {
            // RichTextBox Ctrl+B/I/U biçimlendirmesini kendisi yapar; değişiklik olarak işaretle
            if (e.Control && (e.KeyCode == Keys.B || e.KeyCode == Keys.I || e.KeyCode == Keys.U))
            {
                DegisiklikOlayi(null, EventArgs.Empty);
            }
        };

        tablo.Controls.Add(EtiketOlustur("Başlık"), 0, 0);
        tablo.Controls.Add(_txtBaslik, 0, 1);
        tablo.Controls.Add(EtiketOlustur("Kategori / Etiket"), 0, 2);
        tablo.Controls.Add(_txtKategori, 0, 3);
        tablo.Controls.Add(_lblTarih, 0, 4);
        tablo.Controls.Add(EtiketOlustur("İçerik"), 0, 5);
        tablo.Controls.Add(_rtbIcerik, 0, 6);

        _bolme.Panel2.Controls.Add(tablo);
    }

    private static Label EtiketOlustur(string metin) => new()
    {
        Text = metin,
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
        Padding = new Padding(0, 4, 0, 2)
    };

    // =====================================================================
    //  Form olayları
    // =====================================================================

    private void MainForm_Load(object? sender, EventArgs e)
    {
        _bolme.SplitterDistance = 300;

        YuklemeSonucu sonuc = _depo.Yukle();

        if (sonuc.Durum is YuklemeDurumu.Bozuk or YuklemeDurumu.ErisimHatasi)
        {
            MessageBox.Show(this, sonuc.Mesaj, "Notlar yüklenirken sorun oluştu",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        ListeyiYenile(null);
        IlkNotuSec();
        Durum(sonuc.Mesaj.Split('\n')[0]);
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!DegisiklikKontrolu())
        {
            e.Cancel = true;
        }
    }

    private void LstNotlar_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_yukleniyor)
        {
            return;
        }

        var yeniNot = _lstNotlar.SelectedItem as Not;
        if (yeniNot is null || ReferenceEquals(yeniNot, _seciliNot))
        {
            return;
        }

        if (!DegisiklikKontrolu())
        {
            // Kullanıcı vazgeçti: listedeki seçimi eski notta tut
            _yukleniyor = true;
            _lstNotlar.SelectedItem = _seciliNot;
            _yukleniyor = false;
            return;
        }

        NotuDuzenleyicideGoster(yeniNot);
    }

    private void DegisiklikOlayi(object? sender, EventArgs e)
    {
        if (_yukleniyor)
        {
            return;
        }

        _degisti = true;
        Durum("Kaydedilmemiş değişiklikler var.");
        OtomatikKaydiPlanla();
    }

    // =====================================================================
    //  Not işlemleri (ekle / düzenle / sil / dışa aktar)
    // =====================================================================

    private void YeniNot()
    {
        if (!DegisiklikKontrolu())
        {
            return;
        }

        _yukleniyor = true;
        _lstNotlar.ClearSelected();
        _yukleniyor = false;

        NotuDuzenleyicideGoster(null);
        _txtBaslik.Focus();
        Durum("Yeni not hazır. Başlık ve içerik girip Kaydet'e basın.");
    }

    /// <summary>
    /// Düzenleyicideki içeriği kaydeder: yeni notsa koleksiyona ekler, değilse günceller;
    /// ardından JSON dosyasına yazar.
    /// </summary>
    /// <param name="sessiz">true ise (otomatik kaydetme) uyarı kutusu gösterilmez.</param>
    /// <returns>Kayıt başarılıysa true.</returns>
    private bool NotuKaydet(bool sessiz = false)
    {
        string baslik = _txtBaslik.Text.Trim();
        if (baslik.Length == 0)
        {
            if (!sessiz)
            {
                MessageBox.Show(this, "Not başlığı boş olamaz. Lütfen bir başlık girin.", "Eksik bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                _txtBaslik.Focus();
            }
            return false;
        }

        bool yeniMi = _seciliNot is null;
        Not kayit = _seciliNot ?? new Not();

        kayit.Baslik = baslik;
        kayit.Kategori = _txtKategori.Text.Trim();
        kayit.Icerik = _rtbIcerik.Text;
        kayit.IcerikRtf = _rtbIcerik.Rtf;
        kayit.DuzenlemeTarihi = DateTime.Now;
        if (yeniMi)
        {
            kayit.OlusturmaTarihi = kayit.DuzenlemeTarihi;
            _depo.Notlar.Add(kayit);
        }

        if (!_depo.Kaydet(out string hata))
        {
            if (yeniMi)
            {
                _depo.Notlar.Remove(kayit);
            }
            MessageBox.Show(this, $"Notlar dosyaya kaydedilemedi:\n{hata}", "Kayıt hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Durum("Kaydetme başarısız oldu.");
            return false;
        }

        _seciliNot = kayit;
        _degisti = false;
        _otomatikKaydetZamanlayici.Stop();
        TarihEtiketiniGuncelle();
        SilDugmeleriniGuncelle();
        ListeyiYenile(kayit.Id);
        Durum(yeniMi
            ? $"Not eklendi ve kaydedildi ({DateTime.Now:HH:mm:ss})."
            : $"Not güncellendi ve kaydedildi ({DateTime.Now:HH:mm:ss}).");
        return true;
    }

    private void NotuSil()
    {
        if (_seciliNot is null)
        {
            MessageBox.Show(this, "Silinecek kayıtlı bir not seçili değil.", "Sil",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        DialogResult cevap = MessageBox.Show(this,
            $"\"{_seciliNot.Baslik}\" başlıklı not kalıcı olarak silinsin mi?",
            "Silme onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (cevap != DialogResult.Yes)
        {
            return;
        }

        Not silinecek = _seciliNot;
        int sira = _depo.Notlar.IndexOf(silinecek);
        _depo.Notlar.Remove(silinecek);

        if (!_depo.Kaydet(out string hata))
        {
            // Dosyaya yazılamadıysa notu geri koy ki bellek ile dosya tutarsız kalmasın
            _depo.Notlar.Insert(Math.Max(sira, 0), silinecek);
            MessageBox.Show(this, $"Silme işlemi dosyaya kaydedilemedi:\n{hata}", "Kayıt hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _degisti = false;
        _otomatikKaydetZamanlayici.Stop();
        _seciliNot = null;
        ListeyiYenile(null);
        IlkNotuSec();
        Durum("Not silindi.");
    }

    private void DisaAktar()
    {
        // Dışa aktarılacak içerik kaydedilmiş not olmalı; bekleyen değişiklik varsa önce kaydedilir.
        if (_seciliNot is null || _degisti)
        {
            if (!NotuKaydet())
            {
                return;
            }
        }

        if (_seciliNot is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Notu düz metin olarak dışa aktar",
            Filter = "Metin dosyası (*.txt)|*.txt",
            DefaultExt = "txt",
            AddExtension = true,
            FileName = GecerliDosyaAdi(_seciliNot.Baslik)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (_depo.DisaAktarTxt(_seciliNot, dialog.FileName, out string hata))
        {
            Durum($"Not dışa aktarıldı: {dialog.FileName}");
            MessageBox.Show(this, $"Not başarıyla dışa aktarıldı:\n{dialog.FileName}", "Dışa aktarma",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show(this, $"Dışa aktarma başarısız:\n{hata}", "Dışa aktarma hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            Durum("Dışa aktarma başarısız oldu.");
        }
    }

    private void YenidenYukle()
    {
        if (!DegisiklikKontrolu())
        {
            return;
        }

        YuklemeSonucu sonuc = _depo.Yukle();
        if (sonuc.Durum is YuklemeDurumu.Bozuk or YuklemeDurumu.ErisimHatasi)
        {
            MessageBox.Show(this, sonuc.Mesaj, "Notlar yüklenirken sorun oluştu",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _seciliNot = null;
        ListeyiYenile(null);
        IlkNotuSec();
        Durum(sonuc.Mesaj.Split('\n')[0]);
    }

    private void VeriKonumunuGoster()
    {
        MessageBox.Show(this, $"Notlar şu dosyada saklanır:\n\n{_depo.DosyaYolu}", "Veri dosyası",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Hakkinda()
    {
        MessageBox.Show(this,
            "Not Defteri\nNesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi\n\n" +
            "Dosya işlemleri (System.IO) ve JSON serileştirme (System.Text.Json) ile\nkalıcı not saklama uygulaması.",
            "Hakkında", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // =====================================================================
    //  Yardımcı metotlar
    // =====================================================================

    /// <summary>
    /// Kaydedilmemiş değişiklik varsa kullanıcıya sorar.
    /// false dönerse işlem iptal edilmelidir.
    /// </summary>
    private bool DegisiklikKontrolu()
    {
        if (!_degisti)
        {
            return true;
        }

        DialogResult cevap = MessageBox.Show(this,
            "Kaydedilmemiş değişiklikler var. Kaydedilsin mi?",
            "Kaydedilmemiş değişiklikler", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

        switch (cevap)
        {
            case DialogResult.Yes:
                return NotuKaydet();
            case DialogResult.No:
                _degisti = false;
                _otomatikKaydetZamanlayici.Stop();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Not listesini (arama filtresine göre) yeniler ve istenen notu seçili yapar.</summary>
    private void ListeyiYenile(Guid? secilecekId)
    {
        string aranan = _txtAra.Text.Trim();
        List<Not> gosterilecek = _depo.Notlar
            .Where(n => n.Eslesir(aranan))
            .OrderByDescending(n => n.DuzenlemeTarihi)
            .ToList();

        _yukleniyor = true;
        _lstNotlar.BeginUpdate();
        _lstNotlar.Items.Clear();
        foreach (Not n in gosterilecek)
        {
            _lstNotlar.Items.Add(n);
        }

        if (secilecekId.HasValue)
        {
            Not? hedef = gosterilecek.FirstOrDefault(n => n.Id == secilecekId.Value);
            if (hedef is not null)
            {
                _lstNotlar.SelectedItem = hedef;
            }
        }
        _lstNotlar.EndUpdate();
        _yukleniyor = false;

        _lblSayi.Text = string.IsNullOrEmpty(aranan)
            ? $"Toplam {_depo.Notlar.Count} not"
            : $"{gosterilecek.Count} / {_depo.Notlar.Count} not";
    }

    /// <summary>Listedeki ilk notu seçip düzenleyicide gösterir; liste boşsa boş "yeni not" ekranı açar.</summary>
    private void IlkNotuSec()
    {
        Not? ilk = _lstNotlar.Items.Count > 0 ? _lstNotlar.Items[0] as Not : null;

        _yukleniyor = true;
        if (ilk is not null)
        {
            _lstNotlar.SelectedItem = ilk;
        }
        else
        {
            _lstNotlar.ClearSelected();
        }
        _yukleniyor = false;

        NotuDuzenleyicideGoster(ilk);
    }

    /// <summary>Verilen notu düzenleyici alanlarına yükler. null verilirse boş (yeni) not ekranı gösterilir.</summary>
    private void NotuDuzenleyicideGoster(Not? kayit)
    {
        _yukleniyor = true;
        try
        {
            _seciliNot = kayit;
            _txtBaslik.Text = kayit?.Baslik ?? string.Empty;
            _txtKategori.Text = kayit?.Kategori ?? string.Empty;

            _rtbIcerik.Clear();
            if (kayit is not null)
            {
                if (!string.IsNullOrEmpty(kayit.IcerikRtf))
                {
                    try
                    {
                        _rtbIcerik.Rtf = kayit.IcerikRtf;
                    }
                    catch (ArgumentException)
                    {
                        // RTF bozuksa düz metne dön
                        _rtbIcerik.Text = kayit.Icerik;
                    }
                }
                else
                {
                    _rtbIcerik.Text = kayit.Icerik;
                }
            }
        }
        finally
        {
            _yukleniyor = false;
        }

        _degisti = false;
        TarihEtiketiniGuncelle();
        SilDugmeleriniGuncelle();
    }

    private void TarihEtiketiniGuncelle()
    {
        _lblTarih.Text = _seciliNot is null
            ? "Yeni not — henüz kaydedilmedi"
            : $"Oluşturma: {_seciliNot.OlusturmaTarihi:dd.MM.yyyy HH:mm}    |    Son düzenleme: {_seciliNot.DuzenlemeTarihi:dd.MM.yyyy HH:mm}";
    }

    private void SilDugmeleriniGuncelle()
    {
        bool aktif = _seciliNot is not null;
        _btnSil.Enabled = aktif;
        _mnuSil.Enabled = aktif;
    }

    /// <summary>Seçili metne kalın / italik / altı çizili biçimi uygular veya kaldırır.</summary>
    private void StilDegistir(FontStyle stil)
    {
        Font mevcut = _rtbIcerik.SelectionFont ?? _rtbIcerik.Font;
        _rtbIcerik.SelectionFont = new Font(mevcut, mevcut.Style ^ stil);
        _rtbIcerik.Focus();

        _degisti = true;
        Durum("Kaydedilmemiş değişiklikler var.");
        OtomatikKaydiPlanla();
    }

    private void OtomatikKaydiPlanla()
    {
        if (_mnuOtomatikKaydet.Checked)
        {
            _otomatikKaydetZamanlayici.Stop();
            _otomatikKaydetZamanlayici.Start();
        }
    }

    private void OtomatikKaydetZamanlayici_Tick(object? sender, EventArgs e)
    {
        _otomatikKaydetZamanlayici.Stop();
        if (_mnuOtomatikKaydet.Checked && _degisti)
        {
            NotuKaydet(sessiz: true);
        }
    }

    private void Durum(string mesaj) => _lblDurum.Text = mesaj;

    /// <summary>Başlığı dosya adı olarak kullanılabilecek hâle getirir.</summary>
    private static string GecerliDosyaAdi(string baslik)
    {
        string ad = string.IsNullOrWhiteSpace(baslik) ? "not" : baslik.Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            ad = ad.Replace(c, '_');
        }
        return ad;
    }
}
