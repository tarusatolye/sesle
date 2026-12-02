# Sesle

Windows, macOS ve Linux için bağımsız sistem/uygulama ses mikseri, çıkış cihazı seçimi ve 10-bant ekolayzır uygulaması (**Tarus** ekosistemi modülü).

## Özellikler

- **Ana Ses ve Sessiz Kontrolü**: Sistem genelinde ses seviyesi ve hızlı sessize alma.
- **Çıkış Cihazı Değiştirme**: Aktif ses çıkış cihazlarını listeleme ve tek tıkla varsayılan oynatma cihazını değiştirme (Windows WASAPI / `IPolicyConfig`, Linux `pactl`, macOS `osascript`).
- **Uygulama Bazlı Ses Mikseri**: Çalışan her uygulamanın ses seviyesini ve sessiz durumunu ayrı ayrı ayarlama.
- **10-Bant Ekolayzır**: `31 Hz – 16 kHz` arası profil kaydı ve Windows üzerinde **Equalizer APO** entegrasyonu.
- **Bağımsız Masaüstü Uygulaması**: 10 Tarus teması, TR/EN dil desteği ve sistem tepsisi küçültme.

## Geliştirme ve Derleme

```bash
npm install
npm run tauri build -- --no-bundle
```

Komut satırı donanım/ses doğrulaması:

```bash
sesle.exe --probe
```
