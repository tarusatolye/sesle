<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/afis-koyu.svg">
  <source media="(prefers-color-scheme: light)" srcset="docs/readme/afis-acik.svg">
  <img alt="Sesle — Windows" src="docs/readme/afis-koyu.svg" width="100%">
</picture>

<p align="center">
  <a href="LICENSE"><img alt="Lisans: MIT" src="https://img.shields.io/badge/lisans-MIT-c8b89a?style=flat-square&labelColor=0c0b0a"></a>
  <img alt="Platform: Windows" src="https://img.shields.io/badge/platform-Windows-c8b89a?style=flat-square&labelColor=0c0b0a">
  <a href="https://github.com/tarusatolye/sesle/releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/tarusatolye/sesle?style=flat-square&color=c8b89a&labelColor=0c0b0a&label=s%C3%BCr%C3%BCm"></a>
</p>

<p align="center"><b>Türkçe</b> · <a href="README.en.md">English</a></p>

**Sesle**, Windows 10/11 için sistem ana sesini, uygulama bazlı ses mikserini, çıkış cihazı seçimini ve **10-Bant Ekolayzır (Equalizer APO)** ayarlarını sistem tepsisinden anında yöneten hafif, native C# / WPF masaüstü uygulamasıdır.

### ◢ Ekran Görüntüleri

| Tarus Görünümü | Windows Görünümü |
|---|---|
| ![Sesle Tarus Görünümü](docs/screenshots/sesle-flyout.png) | ![Sesle Windows Görünümü](docs/screenshots/sesle-windows.png) |

![Sesle 10-Bant Ekolayzır](docs/screenshots/sesle-eq.png)

### ◢ Ne yapar

- **Ana Ses & Uygulama Mikseri (WASAPI)**: Sistem ana sesini ve çalışan her uygulamanın ses seviyesini/sessiz durumunu ayrı ayrı ayarlayın.
- **Tek Tıkla Çıkış Cihazı Değiştirme**: Hoparlör, kulaklık ve monitör ses çıkışları arasında tepsi penceresinden veya kısayolla anında geçiş yapın.
- **10-Bant Ekolayzır (`31 Hz – 16 kHz`)**: Equalizer APO entegrasyonu ile gerçek zamanlı 10-bant EQ ayarı ve hazır profiller.
- **Uygulama Kuralları (Otomatik EQ)**: Belirli bir uygulama veya oyun öne geldiğinde seçili EQ profilini ya da o uygulamaya özel 10-bant EQ ayarını otomatik uygular.
- **İki Pencere Stili (Tarus / Windows)**: Tarus kart görünümü veya Windows yerel stilini seçin; filtre menüsünden tepsi bölümlerini özelleştirin.
- **Global Kısayollar & OSD Bildirimi**: Ses artırma/azaltma, sessize alma, EQ modu döndürme ve çıkış cihazı değiştirme kısayolları ile kompakt masaüstü OSD bildirimi.
- **Taşınabilir (`portable.flag`) Modu**: `Sesle.exe` yanında `portable.flag` varsa tüm ayarlar `.exe` yanındaki `data` klasöründe saklanır.
- **Çift Dil ve Tema**: 9 Tarus teması (Sistem dahil), özel vurgu rengi ve anında **Türkçe / English** dil desteği.
- **Yerel Bağlantı**: Uygulama açıkken aynı bilgisayardaki programlar da sesi okuyup değiştirebilir: [yerel bağlantı](docs/yerel-baglanti.md).

### ◢ Kurulum

[**Son sürümü indir →**](https://github.com/tarusatolye/sesle/releases/latest)

- **Windows 10/11:** `Sesle.exe` dosyasını indirip çalıştırın. İmzasız sürümde SmartScreen uyarı verirse *Ek bilgi → Yine de çalıştır*ı seçin.

### ◢ Kaynaktan derleme

```powershell
powershell -ExecutionPolicy Bypass -File .\native\build.ps1
.\native\dist\Sesle.exe --probe
.\native\dist\Sesle.exe --self-test
```

### ◢ Lisans ve atıf

- Kullanım koşulları ve sorumluluk reddi: [KULLANIM-SOZLESMESI.md](KULLANIM-SOZLESMESI.md)
- Açık kaynak lisansı: [LICENSE](LICENSE)

<p align="center"><sub><a href="https://tarus.tr">tarus.tr</a> · <a href="mailto:bilgi@tarus.tr">bilgi@tarus.tr</a> · PAFTA 12 · MİKSER · ÇARŞAMBA, SAMSUN</sub></p>
