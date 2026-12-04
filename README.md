# Sesle

🇹🇷 **Türkçe** | [🇬🇧 English](README.en.md)

[![Sürüm](https://img.shields.io/badge/s%C3%BCr%C3%BCm-0.2.0-2c7be5?style=flat-square)](https://github.com/tarusatolye/sesle/releases/tag/0.2.0)
[![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0f172a?style=flat-square)](#)
[![Lisans](https://img.shields.io/badge/lisans-MIT-16a34a?style=flat-square)](LICENSE)

**Sesle**, Windows 10/11 için sistem ana sesini, uygulama bazlı ses mikserini, çıkış cihazı seçimini ve **10-Bant Ekolayzır (Equalizer APO)** ayarlarını sistem tepsisinden anında yöneten hafif, native C# / WPF masaüstü uygulamasıdır.

## Ekran Görüntüleri

| Tarus Görünümü | Windows Görünümü |
|---|---|
| ![Sesle Tarus Görünümü](docs/screenshots/sesle-flyout.png) | ![Sesle Windows Görünümü](docs/screenshots/sesle-windows.png) |

![Sesle 10-Bant Ekolayzır](docs/screenshots/sesle-eq.png)

## Öne Çıkan Özellikler

- **Ana Ses & Uygulama Mikseri (WASAPI)**: Sistem ana sesini ve çalışan her uygulamanın ses seviyesini/sessiz durumunu ayrı ayrı ayarlayın.
- **Tek Tıkla Çıkış Cihazı Değiştirme**: Hoparlör, kulaklık ve monitör ses çıkışları arasında tepsi penceresinden veya kısayolla anında geçiş yapın.
- **10-Bant Ekolayzır (`31 Hz – 16 kHz`)**: Equalizer APO entegrasyonu ile gerçek zamanlı 10-bant EQ ayarı ve hazır profiller.
- **Uygulama Kuralları (Otomatik EQ)**: Belirli bir uygulama veya oyun öne geldiğinde seçili EQ profilini ya da o uygulamaya özel 10-bant EQ ayarını otomatik uygular.
- **İki Pencere Stili (Tarus / Windows)**: Tarus kart görünümü veya Windows yerel stilini seçin; filtre menüsünden tepsi bölümlerini özelleştirin.
- **Global Kısayollar & OSD Bildirimi**: Ses artırma/azaltma, sessize alma, EQ modu döndürme ve çıkış cihazı değiştirme kısayolları ile kompakt masaüstü OSD bildirimi.
- **Taşınabilir (`portable.flag`) Modu**: `Sesle.exe` yanında `portable.flag` varsa tüm ayarlar `.exe` yanındaki `data` klasöründe saklanır.
- **Çift Dil ve Tema**: 9 Tarus teması (Sistem dahil), özel vurgu rengi ve anında **Türkçe / English** dil desteği.

## Derleme ve Doğrulama

```powershell
powershell -ExecutionPolicy Bypass -File .\native\build.ps1
.\native\dist\Sesle.exe --probe
.\native\dist\Sesle.exe --self-test
```

## macOS

Tauri sürümü macOS 11+ üzerinde çalışır: ana ses, çıkış cihazı listesi ve değiştirme (CoreAudio). macOS uygulama bazlı ses ve sistem geneli ekolayzırı desteklemez; bu bölümler macOS'ta boş/pasif kalır.

```bash
npm install
npm run tauri build -- --bundles app
src-tauri/target/release/bundle/macos/Sesle.app/Contents/MacOS/sesle --probe
```

## Kullanım Sözleşmesi ve Lisans

- Kullanım koşulları ve sorumluluk reddi: [KULLANIM-SOZLESMESI.md](KULLANIM-SOZLESMESI.md)
- Açık kaynak lisansı: [LICENSE](LICENSE)
