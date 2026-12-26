# Yerel bağlantı (Windows)

Sesle açıkken aynı bilgisayardaki programlar (örneğin tMasa) sesi okuyabilir ve değiştirebilir. Bağlantı ağa açılmaz. Dili tSes'inkiyle aynıdır, yalnız boru adı farklıdır.

- Ad: `\\.\pipe\sesle-<Windows oturum numarası>`
- Bağlantı başına bir istek ve bir yanıt. İkisi de UTF-8, tek satır JSON; satır `\n` ile biter. İstek en çok 4096 bayt.
- Sesle kapalıysa boru yoktur, bağlanma hemen «bulunamadı» ile biter.
- Bağlanan program kendi süresini koymalı ve borunun sahibinin kendi kullanıcısı olduğunu denetlemelidir.
- Ekolayzır ve ayarlar bu yoldan değişmez.

Durum:

```json
{"surum":1,"islem":"durum"}
{"surum":1,"cikis":{"ses":60,"sessiz":false,"cihazlar":[{"kimlik":"…","ad":"…","secili":true}]},"giris":{"ses":70,"sessiz":false,"cihazlar":[…]},"uygulamalar":[{"kimlik":"…","ad":"…","ses":40,"sessiz":false}]}
```

Seçili cihaz yoksa `ses` ve `sessiz` `null` olur.

Değiştirme (`ses` 0-100; verilmeyen alan olduğu gibi kalır). Yanıt `{"surum":1}`:

```json
{"surum":1,"islem":"ses","ses":60}
{"surum":1,"islem":"ses","sessiz":true}
{"surum":1,"islem":"mikrofon","sessiz":true}
{"surum":1,"islem":"uygulama","kimlik":"…","ses":40}
{"surum":1,"islem":"cikis","kimlik":"…"}
{"surum":1,"islem":"giris","kimlik":"…"}
```

Pencereyi açma:

```json
{"surum":1,"islem":"goster"}
{"surum":1}
```

Hata yanıtı: `{"surum":1,"hata":"istek"}`. Değerler: `istek` (bozuk, yarım ya da sınırı aşan istek), `surum`, `islem`, `kimlik` (böyle bir cihaz ya da uygulama yok), `cihaz` (seçili ses cihazı yok), `uygulanamadi`.
