# Kervansaray — Claude notları
Ortak kuralların tek kaynağı: emreanduv/kervan-yolu `CLAUDE.md` (işe başlamadan oku). Proje kontrol listesi: "Tüm Oyunlar ve Uygulamalar" projesi `claude/yayin-oncesi-kontrol-listesi.md`.
Tasarım referansı: tarayıcı önizlemesi (three.js) — misafir akışı, temizlik, çay ocağı, balon turu, açılabilir alanlar, FM2010 çizgisinde menüler, dil ekranı, 1923 seviye imzası.
Altyapı emreanduv/uc-yurdu'dan alındı (URP, GameCI WebGL → webgl dalı → GitHub Pages).

### Mola ve ana menüye dönüş (Emre'nin kuralı, 9 Aralık 2026; bütün oyun ve uygulamalar, mevcut ve yeni)
Emre: "pause düğmesiz, ana sayfaya dön düğmesiz piyasaya çıkmayalım." Bu evrenin pazarlık edilmeyen kurallarındandır; eksik olan derleme mağazaya gitmez. Gelişim Defteri G128, evren kitabı 11. bölüm.
- **Mola düğmesi:** oyun sırasında ekranda her zaman görünür (iki dik çubuk CSS ile ya da `❚❚`; iOS emojiye çevirmesin). Klavyede Esc / P, oyun kolunda Start, klasik kumandada MENÜ aynı molayı açar.
- **Molada her şey durur:** oyun zamanı, sayaçlar, düşmanlar, misafir sabrı, bant, araç; dokunuşlar oyuna geçmez. Duvar saatiyle (`performance.now()`) işleyen sayaçlar molada kaydırılır, dönüşte kalan süre eksilmemiş olur.
- **Mola ekranı:** Devam et (öne çıkan), Ana menü (önce kaydedilir; kayıp olacaksa iki dokunuşla onay), Nasıl Oynanır ve Ayarlar, ses düğmeleri (Müzik / Efektler / Konuşmalar). Ana menüde "Kaldığın yerden devam et".
- **Arka plana gidince kendiliğinden mola:** bildirim, arama, kilit ekranı, başka uygulama (`visibilitychange`; Godot'ta `NOTIFICATION_APPLICATION_FOCUS_OUT/PAUSED`). Oyuncu döndüğünde oyunu mola ekranında bulur, kaybetmiş olmaz.
- **Uygulamalarda karşılığı:** her ekrandan tek dokunuşla ana sayfaya dönüş (alt sekme ya da geri düğmesi); ses ya da okuma oynatan ekranda durdur düğmesi.
- **Denetim:** telefon ölçüsünde (390×844 ve 844×390) mola düğmesi görünüyor mu; molada 10 sn bekle, hiçbir sayaç ilerlemiyor mu; `document.hidden` taklidi + `visibilitychange` ile mola ekranı açılıyor mu; Ana menü kaydedip dönüyor mu. Cihazda: oyna, bildirime bak, dön.
- Örnekler: Dönen Sofra `www/index.html` (`mola`, `molaYaz`, `#pau`), Kurt Yolu `src/rehber.js` `mola` + `src/kumanda.js`, Tamga Yolu `src/menuler.js` START → ANA MENÜ.


### Durum (10 Aralık 2026)
- Yerler: Göreme (loc 0) ve Pamukkale (loc 1); dünya `SetLocation` ile yeniden kurulur. Modlar: free, freep, career, career2 (her biri ayrı PlayerPrefs kaydı).
- Mağaza zorunluları: mola (Esc/P, arka planda kendiliğinden, WebGL'de visibilitychange → `WebHidden`), atlanabilir rehber (`Guide.cs`), Ayarlar (Müzik/Efekt, Dil, Tema, Puan ver, Paylaş, Bize yaz, Rehber, Verilerimi sil iki dokunuş, Sürüm), Tam Sürüm ekranı + geri yükle.
- `Store` (Contact.cs) şimdilik satın almayı açmaz; StoreKit / Play Billing mağaza derlemesinde bağlanacak. "Bize yaz" adresi derlemede repo değişkeni FEEDBACK_MAIL'den gelir.
- Mağaza: `ios.yml` (TestFlight), `android.yml` (.aab), `asc-bundle-id.yml` (com.anduv.kervansaray kayıtlı). Metinler `store/magaza-metinleri.md`.
- Kadın misafir modeli yok: Quaternius Universal Base Characters (CC0) indirilecek.

- 10 Ara 2026: Kadın misafirler eklendi (misafir0/2/4/5): Quaternius Universal Base Characters kadın gövdesi + Modular Outfits Female_Peasant/Female_Ranger, Hair_Buns, Eyebrows_Female (CC0). FEEDBACK_MAIL repo değişkeni tanımlı. App Store Connect uygulama kaydı hâlâ Emre'nin girişini bekliyor (Apple girişi iframe içinde, otomatik doldurulamıyor).
