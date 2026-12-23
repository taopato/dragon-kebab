# Dragon Kebab — Profesyonel oyun planı ve Codex devri

**Tarih:** 2026-12-12 (Türkiye saati)
**Yazan:** Claude
**İncelenen:** Codex'in `4de6f4a`, `9ccf478`, `9dc39ba`, `812da10` commit'leri.
**Doğrulama:**
- EditMode testleri 39/39 geçti.
- Sıfır kayıt ile `--autoplay` 155 sn koşuldu: 21 satış, 0 kayıp, 0 takılma, `insideSolid` 0.
- Ekran görüntüleri incelendi: `Artifacts/shots/review_fresh/`, Codex'in `Tas-Firin-Avlusu.png`, `Elmas-Pazari.png`, `Bolge-Gecisi.png`, `Yeni-Rotalar.png`.

**Hedef (Tarık):** App Store ve Google Play'e çıkacak, oynanabilir, **sıkıcı olmayan**, profesyonel görünen bir oyun.

Bu belge Codex'in sıradaki iş listesidir. Sıra **P0 → P1 → P2 → P3**. Her madde ayrı bir commit olur. Her commit'ten sonra defter güncellenir: `C:\EvArkadasimProje\GitHubRepos\EJDERHA_KEBAPCISI_PROJE.md` §11 ve §13.

---

## 1. Codex'in işi: değerlendirme

### 1.1 İyi olanlar (korunacak)

- **`RegionProfile`:** Bölge başına yerleşim, av sayısı, kuyruk, yol yönü, şef ve köylü kıyafeti tek yerde toplanmış. Doğru yaklaşım.
- **Gerçek Kral dövüşü ve GİT ile bölge geçişi** test edilmiş. Elmaslar kayıtta doğru taşınıyor.
  - `SaveData.InitializeGemWallet` eski kayıtlara da bölge ödülünü veriyor.
- **Fırın avlusu:** Orman ve Çöl'de bölgeye özgü bir yemek zinciri var. Fikir doğru.
- **Harita metinleri:** "New region unlocked", "Completed" kartları ve Peak sonrası "yeni rotalar" metni temiz.
- **Testler:** Testler 39'a çıktı ve ekonomi fonksiyonları (`TrySpendGems`, `CanEarnGemAd`) test ediliyor.
- **Android:** Simge ve APK imza/hizalama kontrolleri tamam.

### 1.2 Düzeltilmesi gerekenler (Codex'in işinden)

| # | Sorun | Neden önemli | Dosya |
|---|---|---|---|
| K1 | **Elmas Pazarı ham görünüyor.** Düz koyu panel, düz mavi düğmeler; UiKit kart dilini (parşömen kart, kırmızı başlık kurdelesi, kabartmalı düğme) kullanmıyor. | Oyunun geri kalanı kart dilinde, bu panel "yarım kalmış" görünüyor. | `UI/GemMarket.cs` |
| K2 | **"Diamond packs are being prepared" yazısı oyuncuya görünüyor.** | Apple 2.1 (eksik özellik) reddi riski. Yayında yer tutucu metin olmaz. | `UI/GemMarket.cs`, `Core/Loc.cs` (`gems.pending`) |
| K3 | **Elmasın anlamı zayıf.** Harcama yeri yalnız iki şey: 12 elmasa şapkada küçük bir küp, 15 elmasa 150 para. 150 para Ejder Dağı'nda (fiyatlar ×1,6⁴ ≈ ×6,5) neredeyse değersiz. | Oyuncu elması biriktirmek için sebep görmez; ikinci para birimi boşa gider. | `Core/Balance.cs` (`GemCoinReward`), `UI/GemMarket.cs` |
| K4 | **Elmas sayacı ilk saniyeden HUD'da (20).** | Yeni oyuncu henüz ne olduğunu bilmediği bir şeyle karşılaşıyor. Üst bar kalabalık. | `UI/Hud.cs` |
| K5 | **Bölge silahları ilkel küplerden yapılmış** (`RegionalArt.Weapon`). Orman'da Kenney silah modelleri var. | Sonraki bölgelerde silah daha ucuz görünüyor; oyuncu ilerledikçe görsel kalite düşmemeli. | `World/RegionalArt.cs` |
| K6 | **Fırın avlusu yarım görünüyor.** Taş zeminin kenarı düzensiz yama gibi; tabelalar küçük ve sade; avlu kenarında araba ve ağaçlar üst üste. | Yeni bir alanın açılması "ödül" gibi hissettirmeli. | `World/DoughBench.cs`, `World/World.cs`, `World/VillageArt.cs` |
| K7 | **"Village is safe" HUD'da iki satıra kırılıyor** (İngilizce). | İlk kurulum artık İngilizce; ilk ekranda taşan yazı amatör görünür. | `UI/Hud.cs`, `Core/Loc.cs` |
| K8 | **Seri çarpanı cihaz diline göre yazılıyor.** Türkçe Windows'ta İngilizce oyunda "×1,10" çıkıyor (`ToString("×0.00")` kültürden bağımsız değil). | Dil karışıklığı. | `UI/Hud.cs:467` |
| K9 | **Pazardaki reklam satırı:** limit dolunca dokunmak hiçbir şey yapmıyor. Geri bildirim yok. | Küçük ama "bozuk düğme" hissi verir. | `UI/GemMarket.cs` |
| K10 | ✅ (Claude düzeltti) **Belgelerde depo "özel" yazıyordu.** Depo Tarık'ın kararıyla **herkese açık**. | Yanlış bilgi, gizli bilginin depoya girmesine yol açabilir. | Codex devir belgesi, defter §11 |
| K11 | Bölge profili sayıları (`Prey 5, Whelps 2...`) `Balance` dışında, sabit kodda. | Denge turu yaparken tek kaynaktan bakılamıyor. | `Core/RegionProfile.cs` |

---

## 2. Oyun neden sıkıcı olabilir? (oynayarak tespit)

Sıfır kayıtla oynayınca gözlenenler, türdeki başarılı oyunlarla karşılaştırarak:

1. **Köy boş görünüyor.** Avlu çok büyük, turuncu taş bir düzlük. 150. saniyede ekranda 2 ızgara ve bir sürü boş taş var.
   - Türdeki oyunlarda ekran hep dolu: süs, insan, hareket, ışık.
2. **Açılış kareleri okunmuyor.** "Grill #1 Chef 100" yazısı çok küçük. Neyin açılacağı uzaktan anlaşılmıyor.
   - Kilitli şeyin silueti/hayaleti de yok.
3. **Her bölge aynı açılış sırasıyla sıfırdan başlıyor.** Beş bölge × aynı 15–20 açılış tekrarı orta oyunda sıkıcılığın 1 numaralı sebebi.
   - Bölgenin özel kuralı (ateş, kervan, odun) ilk dakikada ortaya çıkmalı.
   - Sonraki bölgeler daha hızlı kurulmalı.
4. **Dalgalar birbirinin aynı.** Her 100 sn aynı karışım geliyor.
   - Dalga ödülü, dalga önizlemesi ve ara patron yok.
5. **Geri dönme sebebi zayıf.**
   - Çevrimdışı kazanç sadece bir toast; 2× reklam teklifi yok.
   - Günlük ödül yok, günlük görev yok.
6. **"2× Income" reklam düğmesi 40. saniyede çıkıyor.** Oyuncu daha oyunu tanımadan reklam teklif etmek ucuz hissettirir.
7. **His (juice) eksikleri.**
   - Titreşim yok.
   - Para HUD'a uçmuyor (kontrol et).
   - Açılış tamamlanınca bina "inşa olma" animasyonu yeterince büyük değil.
8. **Kral dövüşü** sıradan bir dalga gibi. Final anı "büyük" hissettirmeli.

---

## 3. Codex iş listesi (öncelik sırası)

Kurallar:
- Her madde ayrı commit.
- Kabul ölçütleri sağlanmadan sonraki maddeye geçilmez.
- Her görsel iş için ekran görüntüsüyle kontrol (`--shot "@SHOTS@\\ad.png@t"`).
- Her oynanış işinden sonra iki koşu:
  - `bash tools/play.sh <ad> -- --fresh --autoplay --quit-after 300`
  - Beklenen: kayıp ≤ 2, takılma 0, `insideSolid` 0, exception yok.

### P0 — Yayın engelleri ve görünür kusurlar (önce bunlar)

**P0-1 · Elmas Pazarı'nı UiKit kart diline taşı (K1, K2, K9)** ✅ (`8788b67`)
- Panel, Ayarlar ve Demirci paneliyle aynı aile olmalı:
  - `UiKit` kart, `SheetHeader` kurdelesi;
  - satır kartları (sol ikon, ortada ad + açıklama, sağda fiyat düğmesi);
  - fiyat düğmesi yeşil (alınabilir) / gri (yetersiz) / mavi (reklam).
- `gems.pending` satırı tamamen kaldırılır. Gerçek para paketleri P3'e kadar görünmez.
- Reklam limiti dolunca düğme gri olur, dokununca toast çıkar: "Yarın tekrar gel".
- **Kabul:**
  - TR ve EN ekran görüntüsünde panel Ayarlar ile aynı dilde.
  - Yer tutucu metin yok.
  - Taşan yazı yok.

**P0-2 · Elmasa anlam ver (K3, K4)** ✅ (`ecbff15`)
- Elmas harcama yerleri (hepsi bölge fiyatına göre ölçeklenir):
  1. **Anında aç:** Açılış karesinde kalan bedel ≥ %50 ise küçük bir "💎 N" düğmesi çıkar. N = kalan bedel / (dakikalık gelir × 2), en az 3, en çok 30.
  2. **Para paketi:** Sabit 150 yerine "şu anki gelirle 10 dakikalık kazanç" verir (`Economy` saniyelik geliri üzerinden).
  3. **Kozmetik:** Şef kıyafeti/şapka renkleri (en az 4). Rozet küpü yerine görünür bir şapka/önlük rengi.
- HUD elması yalnız öğretici bittikten sonra ya da ilk elmas kazanılınca görünür (`Tutorial.IsComplete`).
- **Kabul:**
  - EditMode testi: anında açma bedeli formülü, para paketi gelirle ölçekleniyor.
  - Yeni kayıtta ilk 60 sn HUD'da elmas yok.

**P0-3 · HUD yazıları ve dil (K7, K8)** ✅ (`39e2939`)
- Durum çipi tek satıra sığmalı: EN "Safe" / "Attack!", TR "Güvende" / "Saldırı!". Ya da `resizeTextForBestFit`.
- Sayı biçimi oyun diline göre olmalı: `Loc.Culture`.
  - Kontrol edilecek yerler: `×0.00`, para, yüzde.
  - Bütün `ToString` çağrılarında `CultureInfo.InvariantCulture` ya da `Loc` kültürü kullanılır.
- Bütün EN metinleri 540×1170 ve 1290×2796 ekran oranında taşma için tara:
  - HUD
  - paneller
  - harita kartı
  - açılış kareleri
  - bölge afişleri
- **Kabul:** TR ve EN için her ekranın görüntüsü `Artifacts/shots/lang/` altında; taşma yok.

**P0-4 · Fırın avlusu ve açılış kareleri okunurluğu (K6)** ✅ (`5bd5827`)
- Avlu zemini ana avluyla aynı düzgün kenarlı taş olur; kenarda düzgün bir bordür olmalı.
- Avlu içine taşan araba ve ağaçlar taşınır.
- Hamur tezgâhı: `stallBench` yanında un çuvalı + hamur topları; yeşil "çalı" görüntüsü kaldırılır.
- **Bütün açılış kareleri:**
  - yazı 1,6× büyür;
  - fiyat altın renkli ve kalın olur;
  - karenin üstünde açılacak şeyin yarı saydam **hayalet modeli** görünür (Grill → ızgara, Chef → şapkalı figür).
- **Kabul:** Orman ve Çöl avlu ekran görüntüsü; 3 farklı açılış karesi yakın çekim.

**P0-5 · Bölge silahları (K5)** ✅ (`b84d1b3`)
- İlkel küp silahlar yerine Orman'daki Kenney silah modelleri kullanılır, bölge rengiyle boyanır (`Art.Tint` / malzeme kopyası).
- Üstüne küçük bir bölge süsü eklenir: buz kristali, alev, kum taşı, mor taş.
- Seviye arttıkça model büyür (Orman'daki gibi).
- **Kabul:** 4 bölgede silah yakın çekimi; Orman'daki kadar ayrıntılı.

**P0-6 · Belge düzeltmeleri (K10, K11)** ✅ (`5a74fc8`)
- "Özel repo" geçen yerler "herkese açık depo" olur.
- `RegionProfile` sayıları `Balance.RegionTuning[]` dizisine taşınır.

### P1 — Sıkıcılığı kır (oyunun kalbi)

**P1-1 · Köyü canlandır** ✅ (`cb8afbf`, H1/H2 sonrası 300 sn Orman koşusu)
- Avlu boyutu açılışa göre "büyüsün":
  - Başta küçük bir taş alan.
  - Her açılışla taş zemin yeni alana yayılır (karo karo açılma animasyonu).
  - Boş alan çimen/toprak kalır.
- Süsler: fener, çiçek saksısı, varil, sandık, bayrak dizisi. Kenney Town/Survival paketlerinden, bölge temasına göre.
- Gezen köylüler: 3–5 NPC, kuyrukta olmayanlar avluda dolaşır, el sallar.
- **Kabul:** 150. saniye ekran görüntüsünde boş taş alan ekranın %30'unu geçmez.

**P1-2 · Bölge başına farklı açılış ritmi** ✅ (`5307a8e`)
- Her bölgenin özel kuralı **ilk 60 saniyede** devreye girer:
  - Buz: ateş ilk açılış.
  - Ateş: kuyu ikinci açılış.
  - Çöl: ilk kervan 3. dakikada.
  - Dağ: balista erken.
- **Usta bonusu:** Bir bölge bitince sonraki bölgede ilk 3 temel açılış (ızgara 1, kasa, tezgâh) hazır gelir. Oyuncu sıkıcı başlangıcı tekrar oynamaz.
- Açılış sırası `RegionProfile` içinde bölgeye göre tanımlanır.
- **Kabul:** Buz/Ateş/Çöl/Dağ sıfırdan 120 sn autoplay; bölge kuralının ilk 60 sn içinde loglanması (`flared=`, `fireWood=`, `caravans=` vb.).

**P1-3 · Dalga çeşitliliği ve ödülü** ✅ (`3feace9`)
- Dalga başlamadan 10 sn önce üstte **dalga önizlemesi:** gelecek ejderha ikonları + sayı.
- Her 5. dalga **ara patron:** büyük ejderha, üstte can çubuğu.
- Dalga bitince **ganimet sandığı:** kapı önüne düşer, oyuncu yürüyünce açılır. İçinden para, bazen 1–3 elmas çıkar.
- Dalga türleri:
  - "hızlı sürü": çok küçük ejderha;
  - "zırhlı": yavaş ve dayanıklı;
  - "uçan": okçular öncelikli.
  - Bölgeye göre karışım.
- **Kabul:** 10 dalgalık koşuda en az 3 farklı tür; ara patron can çubuğu ekran görüntüsü.

**P1-4 · Ejder Kral finali** ✅ (`bf7da4c`)
- Kral gelirken:
  - kamera kısa bir "giriş" yapar (2 sn zoom out);
  - ekran üstünde isim + can çubuğu çıkar;
  - müzik/ses vurgusu olur.
- Kral'ın iki saldırısı:
  1. **Alev alanı:** Yerde 1,5 sn önce kırmızı daire belirir, sonra yanar. Oyuncu kaçar.
  2. **Çağrı:** Can %50'de 4 yavru çağırır.
- Kral ölünce: yavaş çekim (0,3 sn), konfeti, büyük ödül sandığı.
- **Kabul:** Gerçek dövüş koşusu; oyuncunun alev alanından hasar aldığı ve kaçınca almadığı loglanır.

**P1-5 · Sipariş çeşitliliği** ✅ (`bc118a8`)
- Müşteri sipariş balonunda 1–3 kalem olur: kebap + ayran + bölge yemeği (pide/lahmacun).
- Bölge yemeği açılınca siparişlerin %30'unda çıkar.
- **VIP müşteri** (taçlı): nadiren gelir; sabırsız ama 3× bahşiş verir.
- **Kabul:** 300 sn koşuda çok kalemli sipariş sayısı loglanır (`multi=`); kayıp ≤ 2.

**P1-6 · His (juice) turu** ✅ (`13c6fa0`)
- Para kazanınca 3–5 para ikonu HUD sayacına uçar; sayaç "pop" yapar.
- Açılış tamamlanınca bina yerden "zıplayarak" çıkar, toz bulutu ve konfeti çıkar.
- **Titreşim:** Ayarlar'a "Titreşim" anahtarı eklenir.
  - iOS hafif titreşim gerekiyor. Yerel eklenti `Editor/IosPostProcess.cs` gerektirirse **bu kısmı Claude yapar**. Codex yalnız `Sfx`/`Juice` tarafında çağrı noktalarını hazırlar.
- "2× Income" reklam düğmesi ilk 3 dakika ve öğretici bitmeden görünmez.
- **Kabul:** Kısa video kaydı (`--record`) ile göz kontrolü.

### P2 — Geri dönme sebepleri (retention)

**P2-1 · Çevrimdışı kazanç penceresi** ✅ (`81459eb`)
- Toast yerine kart: "Sen yokken X kazandın". Düğmeler: [Al] ve [2× al (reklam)].
- Mevcut `Game.cs` `pendingOfflineCoins` akışı kullanılır.

**P2-2 · Günlük ödül takvimi** ✅ (`c309665`)
- 7 günlük takvim: para, elmas, 7. gün kozmetik şapka.
- Bir gün kaçarsa seri baştan başlar.
- Saat UTC gününe göre (`SaveData` içinde gün ve seri).
- **Kabul:** EditMode testi ile gün atlama ve seri sıfırlama.

**P2-3 · Bölge yıldızları** ✅ (`1632353`)
Her bölgede 3 yıldız:
1. Kral'ı yen.
2. 20 dalga savun.
3. 500 kebap sat.

- Haritada yıldızlar görünür; her yıldız elmas verir.
- Bitmiş bölgeye dönüp yıldız toplamak tekrar oynama sebebi olur.

**P2-4 · Görev çubuğu zinciri** ✅ (`85d7595`)
- Görevler bölge temasına göre çeşitlenir: "5 odun taşı", "3 yangın söndür", "kervana servis et".
- Ödül para + bazen elmas.

### P3 — Yayına hazırlık (Codex'in yapabileceği kısımlar)

| # | İş | Not |
|---|---|---|
| P3-1 | **Sürüm 1.0.0** (`bundleVersion`), Android `versionCode` artışı | `ProjectSettings.asset`; iOS yapı numarasını `release.sh` yazar, dokunma. |
| P3-2 | **Gerçek para paketleri** | **1.0'da yok.** Pazarda gerçek para satırı görünmez. 1.1'de Unity IAP + sunucu doğrulaması. |
| P3-3 | **Mağaza ekran görüntüleri** | `--shot` ile: köy dolu, dalga savaşı, Kral, harita, Buz/Çöl. iPhone 6.9" (1320×2868), 6.5" (1284×2778), Play 1080×1920 + öne çıkan görsel 1024×500. TR + EN. |
| P3-4 | **Mağaza metinleri** | Kısa/uzun açıklama TR + EN, `docs/MAGAZA.md`. Gerçek oyun/marka adı geçmez. |
| P3-5 | **Gizlilik politikası metni** | `docs/privacy.html`. Reklam kimliği, kayıt cihazda. Barındırma (GitHub Pages) Tarık onayıyla. |
| P3-6 | **Performans** | Profiler ile çizim çağrısı ve GC. Hedef orta telefonda 60 FPS. Çok sayıda `Art.Prim` için statik birleştirme (`StaticBatchingUtility`). |
| P3-7 | **Android AAB** | Play App Signing için AAB. Gerçek cihaz testi Tarık'ın telefonunda. |

---

## 4. Değişmeyen kurallar

- **Depo herkese açık.** Gizli bilgi (anahtar, şifre, keystore, profil) asla depoya ve belgelere girmez. İmzalama yalnız GitHub Secrets'ta.
- **Codex'in dokunmayacağı dosyalar:**
  - `tools/ios/`
  - `.github/workflows/`
  - `Editor/IosPostProcess.cs`
  - `Core/AdService.cs`
  - `Core/MonetizationConfig.cs`
  - `Assets/GoogleMobileAds/`
  - imzalama dosyaları
- **TestFlight:** `bash tools/ios/release.sh` çalıştırılabilir. Aynı anda iki yapı başlatılmaz; önce `gh run list -R taopato/dragon-kebab --limit 3` ile kontrol edilir. Araçların kendisi değiştirilmez.
- **Gerçek AdMob kimlikleri ve gerçek para satışı Tarık'ın onayı olmadan açılmaz.**
- **Varlıklar:**
  - Yalnız CC0 ya da uygun lisanslı varlık kullanılır; lisans `Assets/_Game/Licenses` ve defter §10'a yazılır.
  - Başka bir oyunun adı, karakteri ya da görünüşü kopyalanmaz.
- **Aynı anda tek Unity örneği.**
- `.serena/` commit edilmez.

## 5. Sıradaki adım

**P0-1 tamamlandı (`8788b67`).** EditMode 39/39. Windows çekimlerinde Türkçe ve İngilizce kartlar, satın alma sonrası 20→8 elmas, yetersiz bakiye ve günlük video sınırı doğrulandı. Sınır dolduğunda gri düğme her iki dilde de panelin altında mesaj gösterdi. Çekimler `Artifacts/shots/p0-1-market-en/`, `p0-1-market-tr/` ve `p0-1-final-limit-{tr,en}/` altında.

**P0-2 tamamlandı (`ecbff15`).** 42/42 EditMode. İki 300 sn koşuda 50/49 satış, 2/0 kayıp, takılma ve engel ihlali 0. Elmas 55. saniyede gizli ve 65. saniyede görünür. Dört şapka rengi arasında eski rozet sahiplerine Buz Mavisi taşınır. Elmas kısayolu ilerleme pad'leri içindir. Kral meydan okuması altınla başlatılır. Çekimler `Artifacts/shots/p0-2-intro/` ve `p0-2-final-tr/` altında.

**P0-3 · HUD yazıları ve oyun dili (`39e2939`).** 42/42 EditMode. Windows TR ve EN HUD, ayarlar ve harita çekimleri Artifacts/shots/lang altında. İngilizce Windows Türkçe kültürde ×1.20 ve Safe tek satır. 540×1170 ve 1290×2796 portre çekimlerinde HUD, harita, ayarlar, kıyafet ve yükseltme panoları TR/EN incelendi.

**P0-4 · Fırın avlusu ve açılış önizlemeleri (`5bd5827`).** 42/42 EditMode. Orman ve Çöl taş avlu, bordür ve hamur tezgâhı çekimleri ile ızgara, kasiyer ve demirci önizlemeleri doğrulandı.

**P0-5 · Bölge silahları (`b84d1b3`).** 42/42 EditMode. Buz, Ateş, Çöl ve Dağ yakın çekimlerinde mevcut lisanslı modeller, bölgesel renk ve süs doğrulandı.

**P0-6 · Bölge denge verisi ve belgeler (`5a74fc8`).** 42/42 EditMode. Bölge ölçüleri, av sayısı, kuyruk ve yol değerleri Balance.RegionTuning içinde. Referans Orman koşusu 20 satış, kayıp, takılma ve engel ihlali 0.

**P1-1 · Büyüyen, yaşayan köy (`cb8afbf`).** 42/42 EditMode. 150. saniye çekiminde karo genişlemesi ve yürüyen köylüler görüldü. İki 300 sn koşuda 48/43 satış, 1/3 kayıp, takılma ve engel ihlali 0. İkinci koşu müşteri kaybı hedefini bir aştı, P1-5 gelince yeniden ölçülecek.

**P1-2 · Usta başlangıcı ve bölge ritmi (`5307a8e`).** 43/43 EditMode. Buz, Ateş, Çöl, Dağ 120 sn koşuda 8/20/20/18 satış, kayıp, engel ihlali ve takılma 0. Buz ateşi, Ateş 27,8 sn alevlenme, Çöl baştan sıcaklık ve 61 sn kervan, Dağ erken balista pad'i. İlk uygulamada ızgara 2, kasiyer ve ilk aşçı hazır geliyordu. H1 sonrasında ızgara 2 ve kasiyer hazır, ilk aşçı ücretli.

**P1-3 · Dalga çeşitliliği ve ganimet (`3feace9`).** 44/44 EditMode. 10 dalgada hızlı sürü, zırhlı ve uçan birlik çıktı. Önizleme ve Ejder Muhafızı can çubuğu çekildi. 5. ve 10. ganimet 1 ve 2 elmas verdi.

**P1-4 · Ejder Kral finali (`bf7da4c`).** 44/44 EditMode. Gerçek dövüşte yavru çağrısı, hasar, ayrı koşuda alev alanından kaçış ve Orman fethi doğrulandı. Fetihten sonra 40 elmas. Artifacts/shots/p1-4-breath ve p1-4-duel.

**P1-5 · Çok kalemli siparişler ve VIP müşteri (`bc118a8`).** 45/45 EditMode. 300 sn tam tezgâh koşusunda 114 ürün, 21 çok kalemli sipariş, 1 VIP, 1 kayıp, takılma ve ihlal 0. Sıfırdan koşu 46 satış ve 1 kayıp. Müşteri hedefi iki koşuda sağlandı.

**P1-6 · Oyun hissi ve reklam eşiği (`13c6fa0`).** 45/45 EditMode. Altın uçuşları ve açılış efekti Windows klibinde. 2× teklif 175. saniyede gizli, 182'de görünür. Titreşim ayarı çalışıyor, fiziksel titreşim cihaz testinde açık. iOS hafif dokunuşu ayrı kaynak eklentisi olarak geldi.

**P2-1 · Çevrimdışı kazanç kartı (`81459eb`).** 45/45 EditMode. Kazanç kalıcı bekleyen bakiyede. İlk uygulamada Windows simüle ödüllü video yolunda ödeme bir kez toplandı. H1 süre, hak ve tutar sınırlarını güncelledi. TR ve EN kart çekimleri alındı.

**P2-2 · Yedi günlük ödül takvimi (`c309665`).** 47/47 EditMode. Aynı gün ikinci ödül, saatin geri alınması ve gün atlama doğrulandı. Yedinci gün şapka açıldı. Türkçe ve İngilizce kartlar çekildi.

**P2-3 · Bölge yıldızları ve ziyaret (`1632353`).** 48/48 EditMode. Kral, 20 dalga ve 500 kebap yıldızları birer kez elmas verir. Haritadan Orman → Buz → Orman geçişi ve geri dönünce açılışlarla 45 elmasın korunması doğrulandı.

**P2-4 · Bölgeye özel görevler (`85d7595`).** 49/49 EditMode. Odun, yangın ve kervan görevleri kuralları test edildi. Ateş koşusunda yangın görevi normal oynanışla tamamlandı, 40 altın ve 2 elmas alındı, 22 satış ve 0 müşteri kaybı.

**P3 ve telefon geri bildirimi durumu §7 ve §8 altında.** Her madde bitince:
1. defter §13'e bir satır yazılır (saat, commit, ölçüm);
2. bu belgede maddenin yanına ✅ ve commit kimliği eklenir.

---

## 6. Tarık'ın geri bildirimi 3 (2026-12-12 14:40) — analiz ve plan (Claude uyguluyor)

Durum: ⏳ sırada · 🔧 yapılıyor · ✅ bitti (commit).

| # | Tarık'ın notu | Neden oluyor (koddaki karşılığı) | Çözüm |
|---|---|---|---|
| G1 | Para haritadan haritaya taşınıyor; her yeni yer 0'dan başlamalı | `SaveData.money` tek ve ortak; `VillageVisit` açılışları, dalgayı ve görevi saklıyor ama parayı saklamıyor (`SwitchVillage`). | `VillageVisit.money` eklenir. Çıkarken para o köye yazılır; yeni köy 0 ile başlar, eski köye dönünce kendi parası geri gelir. Elmas ve yükseltme seviyeleri ortak kalır. |
| G2a | Mağaza, et deposu, mangallar her haritada aynı yerde | `RegionProfile` yalnız tezgâh, ayran ve ızgarayı birkaç metre kaydırıyor. Depo, kışla, demirci, çadır, çöp ve komi yerleri `Balance`/`World` içinde sabit. | Bölge yerleşimi: köy bölgeye göre **aynalanır** (Buz ve Çöl'de pazar doğuda, mutfak batıda). Depo, kışla, demirci ve çöp de bölgeye göre farklı köşelere taşınır. Bütün konumlar `World.L()` ve `RegionProfile` üzerinden okunur. |
| G2b | Ejderhalar tek alandan geliyor; alan çizimdeki gibi kenarlara doğru büyümeli | Av alanı yalnız kuzeyde (x ±10,5, z 10–28); "Derin Orman" onu kuzeye uzatıyor. Doğu ve batıda alan yok. | Çizime göre iki yeni açılış: **Doğu Avlağı** (yer 1) ve **Batı Avlağı** (yer 2). Kenardaki ağaç sırası kalkar; x ±12…±26 arası yeni av alanı açılır, kendi ejderhaları gelir. Açılınca dalgalar o yönden de gelir. Kamera ve yürüme ağı genişler. |
| G3 | Ejderhalar hep aynı cins | Üç model var (Velociraptor, Dragon, Trex); bölgeler yalnızca boyayı değiştiriyor. | Her bölgeye kendi türleri: gövde biçimi, boynuz, kristal sırt, yelken, kanat ve renk. Örnek: Buz'da kristal sırtlı, Ateş'te lav çatlaklı boynuzlu, Çöl'de yelken sırtlı, Dağ'da taçlı mor. Daha çok model için aynı CC0 kaynaktan Stegosaurus, Triceratops, Parasaurolophus, Apatosaurus ve Yarasa modelleri indirilebilir; **Tarık'ın onayını bekliyor**. |
| G4 | Mangalda pişirme ve et alma alanları birbirinin içine giriyor | Pişirme karesi (x −2,52…−0,52) et bırakma ve pişmiş et alma halkalarının 1,2 m yarıçapına giriyor (merkeze 1,06 / 1,15 m). `Interactor` içinde durulan **bütün** alanları aynı anda işliyor. | Pişirme karesi uzaklaştırılır, halkalar küçültülür. `Interactor` artık yalnız **en yakın** alanı işler. Geliştirici koşusunda alan çakışması ölçülür (`zoneOverlaps=0` şartı). |
| G5 | Arabalı müşteriler her haritada aynı arabalarla geliyor | `Car.Models` hep Kenney şehir arabaları. | Bölge araçları: Buz'da kar motoru ve kızak, Ateş'te demir buhar arabası, Çöl'de kum arabası, Dağ'da dağ arabası. Orman'da şimdiki arabalar kalır. |
| G6 | Karlı bölgede ağaçların çoğu kesilemiyor; ateşten uzakta can azalmalı, yakınında dolmalı; çölde gölge olmalı | Yalnız 6 çam kesilebiliyor. Soğuk yalnız hız düşürüyor, cana dokunmuyor. Çölde oyuncuya etki eden bir sıcak kuralı yok. | **İklim kuralı:** Buz'da ateş (ve ızgara mangalları) dışında can yavaş yavaş azalır, ateşin yanında dolar. Av alanının ve köy kenarlarının her yerinde kesilebilir çamlar olur; oyuncu baltayla keser, odun parçalarını toplar. **Çöl:** gölgelikler (tente, şemsiye, palmiye) ve vaha dışında güneşte can yavaş azalır, gölgede dolar. HUD'da üşüme ve sıcak göstergesi. |
| G7 | Oyun logosu yapay zekâ gibi duruyor; ejderhalı bir logo olsun | Şimdiki simge oyun modellerinden çekilmiş bir sahne. | Elle çizilmiş vektör logo: tek, net bir ejderha başı silueti ve ağzında kebap şişi; kalın kontur, 3–4 düz renk, gradyan ve parıltı yok. iOS 1024 px + Android uyarlanabilir simge. |

Uygulama sırası: G1 → G4 → G2a → G2b → G6 → G5 → G3 → G7 → TestFlight. Her madde ayrı commit; EditMode yeşil, `--fresh --autoplay` koşusunda kayıp ≤ 2, takılma 0.

**Durum (2026-12-12 akşam, Claude):** ✅ hepsi yapıldı. G1 + G4 + G2a + G2b + G6 `46fca1d`, G5 `5e8d6c2`, G3 `471d566`, G7 `399f7c4`. Yerleşim denetleyici: `python tools/layout_check.py` (0 sorun). G3 için beş ek CC0 model Tarık onayıyla `77fb53d` içinde eklendi. El çizimi G7 logosu korundu.

---

## 7. Son TestFlight geri bildirimi · uygulama sırası

| Adım | Geri bildirim | Kabul ölçütü | Durum |
|---|---|---|---|
| H1 | Aç kapa ile fazla altın, ucuz çalışan ve elmasla hızlı geçiş | Kısa aradan ödül yok. İki saatlik kazanç sınırlı, tekrar giriş ödülü çoğaltmaz. Personel yatırımı ve pazar ödülleri bölge fiyatlarında ölçülür. Eski kayıtların ödenmiş bakiyesi ve açılışları korunur. | Doğrulandı · `c189f82` |
| H2 | Av alanları hemen boşalıyor | İlk av erişilebilir. Kuzey ve açık yan sahalarda ayrı stok ve adil yenilenme. 5 dakika boyunca takılma ve spawn hatası kontrolü. | Uygulandı · `ecb7415`. Açılış doğrulandı, 9× Dağ stres koşusunda iki kısa takılma |
| H3 | İçecek çok hızlı üretiliyor ve yığılıyor | Daha yavaş üretim, raf sınırları ve toplam stok/talep freni. Tezgâh, kervan ve araç siparişleri servis edilebilir. | Doğrulandı · `ccd3f84` |
| H4 | Aralıklı ekran bozulması | Claude’un zemin saydamlık sırası düzeltmesi incelenir. Açılış, yürüyüş, menü ve kamera geçişlerinde Windows çekimleri ile telefon doğrulaması ayrı kaydedilir. | Uygulandı · `affe921` ve `2172b78`. iPhone görsel tekrarı açık |
| H5 | Haritanın sonunda gelecek bölgeler görünmüyor | Son adaya erişince ve fethettikten sonra TR/EN kalıcı “Yeni bölgeler yakında” kartı öğesi görünür. | Doğrulandı · `7f44d4e` |
| H6 | İş listesi ve yayımlama | Claude ve Codex commit’leri, tamamlananlar, bağımlılıklar ve yeni TestFlight yapı numarası bu plana ve günlüğe yazılır. | Bitti · TestFlight `1797102516` iç testte, Android test paketleri doğrulandı. Cihaz ve herkese açık mağaza işleri aşağıda. |

**Başlangıç durumu.** Claude'un G1–G7 işleri ana dalda. `80e660d` köy kasası geçişini düzeltti. `77fb53d` lisanslı yeni modeller ve gerçek AdMob yapılandırmasını ekledi. `2172b78` zemin işaretlerinin saydamlık sırasını sabitledi. Bu commit’i içeren TestFlight `1797096363`, Apple tarafından doğrulandı. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/49003956207)

### H1–H5 doğrulama kaydı

- **H1.** Çevrimdışı kazanç için kasiyer, ilk aşçı, servis komisi, kışla ve erzak komisi gerekir. Tam ekipten sonra yapılan her 5 temel satış altını 1 çevrimdışı altın hakkı oluşturur. 10 dk altı sıfır. Tahmini hız %10, süre hesabı en fazla 45 dk. Çevrimdışı kasa tavanı Orman 60, Buz 76, Ateş 92, Çöl 108, Dağ 124. Tavan üstü eski bekleyen tutar yeni sınıra çekilir. Kasaya zaten geçmiş altın, açılışlar ve kısmi ödemeler korunur. Video tek seferde iki katına çıkarabilir. 50/50 EditMode, 300 sn 39 satış, kayıp 1, takılma 0.
- **H1 personel ve gelir.** Orman kasiyeri 110, ilk aşçı 180, ilk servis komisi 300, kışla 500, ilk erzak komisi 550. Diğer bölgeler aynı fiyat katsayılarını kullanır. Usta bonusuyla ikinci ızgara ve kasiyer hazır gelir. Aşçı satın alınır. Personel elmas kısayolu için önce fiyatın %25'i altınla ödenir ve bedel 8–30 elmastır. Altın kesesi 10 dakikalık tahmini geliri verir ancak bölgenin çevrimdışı tavanının üç katında durur. Günlük ve rota sandığı altını düşürüldü.
- **H2.** Kuzey Orman 6 → 9 av ile başlar. Orta ve son bölgelerin av kotaları yükseldi. Doğu/batı birbirini beklemeden sıra ile yenilenir. Oyuncunun 4,75 m içine ek av doğmaz. Ağır yaratıkların canı ilerleyen bölgelere doğru artar. 300 sn yeni kayıtta 37 satış, kayıp/takılma/engel ihlali 0. Dağ stres koşusu sonu doğu 7, batı 7, derin 4. 9× koşuda batı köyünde iki kısa hareket kesintisi sayıldı.
- **H3.** İçecek hazırlanma süresi 6,5 sn, fıçıda 3, kasada 4 ve araç rafında 3 fiziksel yer var. Üretici oyuncu ve komilerin taşıdığını da sayar. İki hazır bardakla bekler ve sipariş geldikçe toplam 7'ye çıkar. Çöl 300 sn koşusu 51 üretilen, 44 satılan içecek, en yüksek stok 7, dört kervan, kayıp 2, takılma 0. 51/51 EditMode.
- **H4.** Claude'un `2172b78` sabit zemin katman sırası ile `affe921` geçici sıfır boyutlu güvenli alan koruması birlikte. Bir iPhone olayı tekrar üretilene kadar genel ekran bozulması kapatılmayacak. 52/52 EditMode. Windows Buz ve ayarlar çekimleri `Artifacts/shots/h4-display/` altında.
- **H5.** Ejder Dağı'na erişilince harita başlığı altında kalıcı TR/EN duyuru. Zirve kartında da keşif metni. Açık ve fethedilmiş ekranlar iki hedef portre boyutunda doğrulandı. 52/52 EditMode. Çekimler `Artifacts/shots/h5-before`, `h5-after`.

## 8. 1.0.0 yayın denetimi

| İş | Durum |
|---|---|
| P0-1–P0-6 ve P1-1–P2-4 | Uygulandı. İki portre boyutunda TR/EN çekim matrisi tamamlandı. Fiziksel titreşim testi açık. |
| P3-1 · Sürüm | `a2f02f0`: 1.0.0, Android sürüm kodu 2. |
| P3-2 · Gerçek para paketleri | 1.1'e planlı. 1.0.0'da pazarda mağaza paketi görünmüyor. |
| P3-3 · Mağaza görselleri | `de44a94` ile 38 PNG. TR ve EN için 6,9 inç 1320×2868, 6,5 inç 1284×2778, Play 1080×1920 ekranları ve iki 1024×500 Play grafiği. Piksel boyutları doğrulandı. Yerel devir dosyasının yanında `Dragon-Kebab-Magaza-Gorselleri.zip`. |
| P3-4 · Mağaza metinleri | `c9f67fb` TR ve EN [mağaza metinleri](MAGAZA.md). |
| P3-5 · Gizlilik | `247881b` ve `46fca1d` ile politika ve Ayarlar bağlantısı. [Canlı politika](https://taopato.github.io/dragon-kebab/privacy.html) HTTP 200. App Store ve Play mağaza formu iç test dışında. |
| P3-6 · Performans | `3517141` ve `55f4d8b`. Aynı Dağ senaryosunda Windows otomatik ölçümü 53 FPS, 1238 → 1148 çizim/örnek ve 5086 → 5118 GC baytı/örnek. Fiziksel orta sınıf telefonda 60 FPS, bellek ve pil doğrulaması açık. |
| P3-7 · Android | `a419391` derleme girişi. 1.0.0 kod 2, ARM64, min API 26, hedef API 36. Test AAB `bundletool validate` ile doğrulandı. APK debug imzası, AAB 16 KB sayfa ayarı ve APK içindeki yedi ARM64 kitaplığının ELF ve ZIP hizalaması doğrulandı. Fiziksel ARM64 açılış testi ve Play yükleme anahtarı açık. |
| Claude G1–G7 | `46fca1d`, `5e8d6c2`, `471d566`, `399f7c4`, `5592f2f`. Sonraki kasa `80e660d`; son tür ve AdMob `77fb53d`; zemin `2172b78`. TestFlight'ta test reklamı yapılandırması kullanılır. |

**Paketlenen kaynak.** Her iki mobil paket `55f4d8b` kaynaklı. Son EditMode 52/52. Son yeni Orman kaydında 300 saniyede 40 satış, 0 kayıp müşteri, 0 takılma ve 0 engel ihlali. Yerleşim denetleyicisi 0 sorun bildirdi. Normal hızlı 10 dk Orman koşusunda ilk satış 30. sn, ikinci ızgara 60. sn, kasiyer 3. dk ve ilk aşçı 5. dk çekiminde gerçekleşmişti. Koşu 108 satış, 2 ayrılan müşteri, 2 tamamlanan dalga, 0 takılma ve 0 engel ihlali ile bitti. 3× hızla ikinci 10 dk koşuda 113 satış, 1 ayrılan müşteri, 3 dalga ve 0 takılma/engel ihlali. Çekimler `Artifacts/shots/release-forest-ten-minute/` ve `release-forest-recheck/` altında.

**TestFlight.** 1.0.0 yapı `1797102516` 12 Aralık 2026 22:37 TSİ'de Apple'da `VALID` oldu ve **Ejderha Ic Test** grubuna açıldı. Yükleme günlüğü `90725` uyarısıyla Nisan 2027'den itibaren iOS 26.2 SDK'dan iOS 27 SDK'ya geçişi bildiriyor. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/49014580929)

### Sıradaki doğrulama ve içerik sırası

1. Aynı Ejder Dağı kaydıyla iPhone'da aç, iki saatlik aradan sonra dön ve hemen tekrar aç. Altın hakkını, harita duyurusunu ve yürüyüş sırasında aralıklı renk/ekran bozulmasını kontrol et. Bozulma görünürse konum, yön, menü durumu ve videoyu günlüğe ekle.
2. Fiziksel ARM64 Android'de test APK'sıyla temiz kurulum, gerçek açılış, ilk satış, kayıt geri yükleme ve orta cihaz performansını ölç. İki platformda gerçek titreşim ve ilk 10 dakika elle doğrulanacak. Batı avlağındaki kısa yol kesintisini normal hızda tekrar dene. Elle yapılan 10 dakikalık cihaz koşusunda ilk satış, açılış ve personel zamanlarını kaydet.
3. Herkese açık mağaza yayını öncesinde App Store Connect yaş derecelendirmesi ve App Privacy, Play veri güvenliği, Play yükleme anahtarı ve üretim paketi tamamlanır. İzin ve reklam davranışı fiziksel cihazda doğrulanır. 1.0.0 iç testte örnek reklam birimleri kullanılır.
4. Yeni içerikte önce mevcut bölgesel menünün davranış farklarını artır. Aynı kasadan sipariş verilsin. En erken iki ürün çalışır durumdayken ek yemek seçilsin. Bölgelere ayrı et stokları ve deri işleme ayrı içerik adımlarıdır. Fırtına Adaları ve Sis Bataklığı adayları harita, üretim döngüsü ve bitiş koşulu birlikte test edildiğinde oynanabilir durak olur.
5. Gerçek parayla elmas paketleri 1.1'de mağaza ürünleri, sunucu işlem doğrulaması ve her iki mağaza sandbox testi tamamlanınca açılır. İlk satıştan önce bekleyen ve iade edilen işlemleri de test et. [Bölge ve elmas tasarımı](BOLGELER_VE_ELMAS.md)

## 9. Mağaza adayı denetimi · 16 Aralık 2026

| Sıra | Kontrol | Sonuç |
| --- | --- | --- |
| 1 | Yerel ilerleme ve eski kayıt | `db60506` kayıt yedeği, eski köy verisi ve seyahatin diske yazılmasından sonra yüklenmesi. Bozuk birincil dosyadan bir önceki sağlam kayıt açılır. Kullanıcı sıfırlama işlemi eski yedeği temizler. |
| 2 | Oynanış algoritması | 54 EditMode testi. Haritada Orman → Buz Geçidi → Orman akışı ve köy açılışlarının elde tutulması doğrulandı. Her bölgede 120 sn 4× koşuda sırasıyla 15 / 8 / 14 / 17 / 18 satış. Kayıp müşteri, malzeme uyumsuzluğu ve engel ihlali 0. Orman hızlandırmasında bir kısa hareket kesintisi gözlendi ve koşu devam etti. |
| 3 | Mağaza içeriği ve destek | `90e7ede` TR/EN oyuncu destek sayfası, anahtar kelimeler, inceleme metni ve platform formları. Destek sayfası HTTP 200. Önceki 38 ekran ve promosyon görseli devir arşivinde. |
| 4 | Android paket ve reklam modu | `8e219ea` ile hedef API 36 sabitlendi. Geliştirme APK/AAB örnek reklam, üretim AAB Play yükleme imzası ile hazırlanır. Üretim derleme yolu geçici QA anahtarıyla test edildi. AAB imzası, min API 26/hedef API 36 ve 16 KB sayfa ayarı doğrulandı. Play hesabındaki yükleme anahtarı açık. |
| 5 | Mobil cihaz ve mağaza işlemleri | iPhone gerçek kayıt, titreşim, reklam izni ve ARM64 Android cihaz açılışı cihazda doğrulanır. App Store Connect inceleme alanları ve Google Play Console hesap/üretim erişimi ayrı işlem olarak açık. |

Mağaza metni, imzalama komutu ve form bağlantıları [MAGAZA.md](MAGAZA.md) içinde. [Oyuncu desteği](https://taopato.github.io/dragon-kebab/support.html) · [Gizlilik](https://taopato.github.io/dragon-kebab/privacy.html)

Kayıt kurtarmasını içeren ilk TestFlight adayı `1797448352`, 22:38 TSİ'de iç test grubuna açıldı. Bölge mutfakları sonraki yapı için §10'da izleniyor. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/49881982073)

## 10. Bölge mutfakları ve görüntü denetimi · 16 Aralık 2026

| Bölge | Üretim ve servis güzergâhı |
| --- | --- |
| Orman Köyü | Öğretici ilk ocağı merkezde bulur. İkinci ocak ve taş fırın doğuya açılır, tezgâh güneybatıda. |
| Buz Geçidi | İlk ocağın çalışma alanı merkezdeki ateşe bakar. İkinci ocak ısıtıcı yatırımı gerektiren doğu kenarında. Buzlu Şiş ocağı pazar tarafında. |
| Ateş Vadisi | Mangal hattı batıda, dürüm ocağı kuzeyde. Depo ve kuyu doğudaki pazar tarafına alınır. |
| Çöl Kervanı | Vaha yakınında ilk mangal, ortada ikinci mangal, batıda açılan taş fırın ve hamur avlusu. Tezgâh ve müşteri hattı güneydoğuda. |
| Ejder Dağı | İlk ocak balistanın doğusunda, ikinci ocak batıdaki depo yolunda, Kralın Tabağı güney üretim hattında. Tezgâh aşağıda ve savunma geçidinden ayrılmış durumda. |

Mangal yönü, bırakma ve alma halkalarını, çalışma karesini, aşçı pad'ini ve fiziksel engeli birlikte döndürür. Kilit kimlikleri aynı kaldı. Eski Çöl kayıtlarında açılmış taş fırın ve hamur tezgâhı batıdaki avluda geri yüklenir.

Görüntü denetiminde kamera geçici boş görüntü alanında son geçerli oranı kullanır. Zemin ve alan işaretleri arasında derinlik mesafesi artırıldı. Harita üst üste açıldığında zaman ölçeği ikinci kez saklanmaz. Buz zemini daha az parlak. Aralıklı iPhone olayı, fiziksel cihazda yeniden gözlenene kadar açık.

İlk 180 sn hareketli kamera koşularında Orman 25, Buz 12, Ateş 24, Çöl 32 ve Dağ 28 satış verdi. Beşinde de takılma, müşteri kaybı, fiziksel engel ihlali ve işlem alanı çakışması sıfır. Sonraki tam kadro koşusunda yürüyüş ağı bazı yan avlaklara doğrudan köy kenarından ulaşmaya çalıştı. Yeni kısıtlı yürüyüş zemini köy, fırın avlusu, av sahaları ve kuzey geçitlerini ayrı alanlar olarak oluşturur.

**Tam kadro tekrar testi.** `819cfd5` kuzey geçitlerini yürüyüş ağına yansıttı. `ef8b8d3` son adayında 58/58 EditMode ve sıfır yerleşim sorunu. Çalışanlar, iki avlak, özel tarif, içecek, araç ve kuleler açık. Her koşu 180 oyun saniyesi ve ilk iki savunma dalgasını içeriyor.

| Bölge | Yemek | Özel tarif | İçecek | Takılma / müşteri kaybı / engel ihlali / işlem alanı çakışması |
| --- | ---: | ---: | ---: | ---: |
| Orman Köyü | 49 | 6 | 18 | 0 / 0 / 0 / 0 |
| Buz Geçidi | 50 | 10 | 20 | 0 / 0 / 0 / 0 |
| Ateş Vadisi | 56 | 13 | 24 | 0 / 0 / 0 / 0 |
| Çöl Kervanı | 56 | 7 | 18 | 0 / 0 / 0 / 0 |
| Ejder Dağı | 49 | 4 | 25 | 0 / 0 / 0 / 0 |

Yemek sütunu özel tarifi içerir. Aynı son kaynakla normal hızda 90 sn Orman, Buz, Ateş, Çöl ve Dağ koşularında sırasıyla 11/10/12/16/8 yemek satıldı. Takılma, müşteri kaybı, engel ihlali ve işlem alanı çakışması 0. Loglar `Artifacts/logs/release-village-{forest,ice,fire,desert,peak}.log`, bölge çekimleri aynı adlarla `Artifacts/shots/` altında. Ejder Dağı kuzeyinde normal yakınlaştırmada arazi kenarı Windows'ta görüldü. Görsel zemin genişletildikten sonra aynı noktanın çekiminde boş şerit kayboldu. `Artifacts/shots/deep-horizon-before` ve `deep-horizon-after` karşılaştırması.

Buz, Ateş, Çöl ve Dağ'a haritanın GİT eylemiyle ayrı ayrı girildi. Geliştirme kayıtlarıyla hazır köyden başlatılan beş ayrı Kral koşusunun tamamında patron dövüş hasarıyla yenildi. Her Kral dört yavru çağırdı. Ejder Dağı'nda alev saldırısından kaçış, bölge tamamlandı işareti ve yeni bölgeler duyurusu doğrulandı. Çekimler `Artifacts/shots/release-map-entry-*`, `release-king-*`, `release-peak-king` ve yerel `Dragon-Kebab-Harita-Testleri.zip` dosyasında.

**Mobil yayın adayı.** `ef8b8d3d41af33be089cbe9b539e4a71921a7f21`. TestFlight `1797450588`, 16 Aralık 2026 23:19 TSİ'de Apple'da `VALID` oldu ve Ejderha Ic Test grubuna açıldı. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/49889713280)

Android 1.0.0 kod 2, ARM64, minimum API 26 ve hedef API 36. Son test APK/AAB imza ve paket doğrulamaları geçti. AAB sayfa ayarı, APK ZIP ve yedi ARM64 ELF yükleme segmenti 16 KB. Android SDK envanteri Google Mobile Ads 25.5.0 ve UMP 4.0.0. Play yükleme imzası ve hesabın mağaza formları açık.

Yerel `Dragon-Kebab-1.0.0-Magaza-Gorselleri.zip` güncel yapının Türkçe ve İngilizce 36 yerel çözünürlüklü oyun çekimini ve iki Play özelliği görselini içerir. Her PNG'nin boyutu ve dosya bütünlüğü kontrol edildi.

### Herkese açık yayına kalan adımlar

1. iPhone'da `1797453579` ile mevcut kayıttan Çöl fırınına ve Ejder Dağı kuzeyine gir. Harita aç/kapat, uygulamayı arka plana alıp dön, titreşimi ve reklam izin ekranını kontrol et. Android'de yerel ARM64 cihazla temiz kurulum, ilk satış ve kayıt yükleme kontrolü yapılır.
2. Apple hesabındaki 1.0.0 sürümüne `1797453579` yapısını bağla. Yaş derecelendirmesi, App Privacy, inceleme iletişim bilgileri, destek bağlantısı ve görselleri tamamla. Çalışma ortamında App Store Connect API kimliği bulunmadı. GitHub'daki mevcut dağıtım kimliği TestFlight işinde çalıştı. [Apple inceleme adımları](https://developer.apple.com/help/app-store-connect/manage-submissions-to-app-review/submit-an-app)
3. Google Play hesabındaki yükleme anahtarıyla `BuildAndroidStoreBundle` çalıştır. Play Console'daki sertifika ile eşleştir. Yükleme anahtarı, Play Console oturumu ve gerekiyorsa kapalı test/üretim erişimi bu aşamanın bağımlılıkları. [Play imzalama](https://developer.android.com/studio/publish/app-signing) · [Play yayın adımları](https://support.google.com/googleplay/android-developer/answer/9859348)

### Android açılışında bulunan sorunlar

x86_64 Android 35 emülatöründe ARM64 test APK'sı kuruldu. Vulkan başlarken ARM çeviri katmanında `libswappywrapper.so` çöktü. Yazılımsal GLES yolu ES 3.1 başlatamadı. Grafik hızlandırmalı emülatörde Swappy kapatılınca Unity grafik başlangıcı tamamlandı ve oyun sahnesi açıldı. Bu koşuda Unity, çalışma sırasında oluşturulan küre ve ağ collider türlerinin kırpıldığını logladı.

`477af92` Android'i standart kare zamanlamasına alır, Unity'nin dinamik ilkel şekiller için istediği iki collider tipini iOS ve Android derlemelerinde korur. Son Android paketi 58/58 EditMode, AAB 16 KB, APK imzası ve altı ARM64 ELF yükleme segmenti kontrolünü geçti. Android 35/GLES 3.1 emülatöründe av ve satışa ulaşıldı. Gerçek ARM64 telefon ve varsayılan Vulkan yolu ayrıca doğrulanacak. [Unity kare zamanlaması](https://docs.unity3d.com/cn/6000.0/ScriptReference/PlayerSettings.Android-optimizedFramePacing.html) · [Unity dinamik şekiller](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/gameobject/createprimitive)

Collider korumasını içeren iOS 1.0.0 yapı `1797453579`, `477af92` kaynağından yüklendi. Apple 17 Aralık 2026 00:07:27 TSİ'de `VALID` olarak işaretledi. **Ejderha Ic Test** grubuna 00:07:28 TSİ'de açıldı. Paket derlemesinde korunan türler `UnityEngine.MeshCollider` ve `UnityEngine.SphereCollider`. Apple yükleme uyarısı `90725`, Nisan 2027 için iOS 27 SDK geçişini bildiriyor. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/49900071265)

**Android tekrar testi.** Android 35, emülatör 37.3.10, donanım hızlandırmalı GLES 3.1. Son 1.0.0 APK'sı beş bölgede açıldı. 120 oyun saniyesinde Orman/Buz/Ateş/Çöl/Dağ satışları 14/4/18/16/16. Beşinde de eksik collider, kayıp müşteri, takılma ve işlem alanı çakışması 0. Ejder Dağı'nda dokunarak haritayı açma, “Yeni bölgeler yakında!” duyurusu, haritayı kapatma ve ana ekrandan oyuna dönüş ekran görüntüsüyle doğrulandı. Yerel `Dragon-Kebab-Android-Bolge-Testleri.zip` ve `Artifacts/logs/android-runtime-*.log` kanıtları.

**Kayıt ve çevrimdışı gelir.** Android 35/GLES 3.1 testinde iki saat eski Orman kaydı kullanıldı. Tam kadrolu köy ve 300 temel satış altınıyla bekleyen ödül 60 oldu. Ekrandaki düğmeyle bakiye 137'den 197'ye çıktı. İşlem kapatılıp hemen açılınca bakiye 197 ve bekleyen ödül 0 kaldı. Ayrı koşuda bozuk ana dosya yedekten açıldı. Tam kadrosu olmayan köyde 137 altın ve 37 elmas korundu.

**Yayın hesabı bulgusu.** Android testinde UMP, yapılandırılan uygulama kimliğine bağlı yayımlanmış form olmadığını bildirdi. Hesapta Android ve iOS için mesaj bağlantısı ve gerekli bölgelerde izin akışı doğrulanacak. [Google UMP kurulumu](https://developers.google.com/admob/unity/privacy)

## 11. Yayın kararı tekrar denetimi · 17 Aralık 2026

- TestFlight yapısı `1797453579` ve ana dal arasındaki fark belge değişikliğiydi. Yeniden 58/58 EditMode ve sıfır yerleşim sorunu. Temiz Windows Orman koşusu 105 oyun saniyesinde 12 satış, sıfır müşteri kaybı, takılma ve alan çakışması. Dağ kuzey kamera çekiminde boş şerit görünmedi. Loglar `Artifacts/logs/release-decision-1712.xml`, `release-check-forest.log` ve `release-check-peak-north.log`. Destek ve gizlilik HTTP 200.
- **iOS kararı.** `1797453579` ile fiziksel iPhone'da mevcut Dağ kaydını koruyarak güncelleme, Dağ kuzeyi, harita ve arka plandan dönüş doğrulanacak. Mümkünse ayrı cihazda temiz kurulumla ilk av, ilk satış ve oyuna yeniden giriş kontrol edilir. Kod taraması yeni bir oyun engeli göstermedi. App Store Connect giriş ekranı gösterdiği için mağaza formu ve yapı seçimi hesaptan doğrulanamadı. İmzalama App Store Connect dağıtım yöntemiyle yapıldı. [Apple gönderim adımları](https://developer.apple.com/help/app-store-connect/manage-submissions-to-app-review/submit-an-app)
- **Reklam kararı.** Tam `1797453579` Xcode çıktısında ATT amaç metni yok. App Privacy beyanı, kullanılan SDK'nın gerçek davranışı ve AdMob mesajlarıyla eşleştirilmeli. Android'de günlüğe düşen eksik izin formunun iOS hesabındaki durumu doğrulanmadı. TestFlight örnek ödüllü reklam kullanır. Fiziksel testte video yüklenmesini, bir kez ödül vermesini ve video kapatılınca oyuna dönüşü doğrula. [Apple takip izni](https://developer.apple.com/support/user-privacy-and-data-use/) · [Google izin akışı](https://developers.google.com/admob/unity/privacy)
- **Android kararı.** Gerçek ARM64 telefonda varsayılan grafik yoluyla açılış ve ilk satış doğrulanacak. Play yüklemesi için hesabın yükleme anahtarıyla imzalanmış üretim AAB'si gerekli. Önceki GLES emülatör koşuları kullanılabilir. Test APK ve test AAB iç test dosyalarıdır.

## 12. Claude devri ve mağaza hesabı · 17 Aralık 2026

- `13a9c77` süre dolan ödüllü reklamın yeniden yüklenmesini, ayrıştırılamayan kayıt için yedeğe dönüşü ve Android reklam Gradle şablonlarını içeriyor. iOS `1797513100` 16:44:49 TSİ'de iç teste açıldı. [TestFlight kaydı](https://github.com/taopato/dragon-kebab/actions/runs/50061342891)
- Ateş koşusundaki `spoiled=19` yerde süresi dolan veya çöp kutusuna atılan etleri sayıyor. Yer ganimeti 30 saniye sonra bozuluyor. Izgara yangını yanma süresini başlatır ve pişirmeyi durdurur. Alev hasarı ve et ömrü bu denetimde değiştirilmedi.
- `4cfe150` tamamlanan sipariş satırlarını kapatır ve kalan satırları aynı kartta toplar. Geliştirme oyuncusu, servis komisi olmadan tezgahta küçük bir ayran stoğu tutar. Üretim sınırı, müşterinin siparişi ve satış kuralları değişmedi. 58/58 EditMode. Çöl 300 sn yeni kayıtta 43 kebap ve 0 ayran verdi. Ayran açılışını öne alan, servis komisi olmayan senaryoda 22 yemek ve 5 ayran, tam kadrolu senaryoda 50 yemek ve 18 ayran satıldı. Testlerde aynı anda Android derlemesi de çalışıyordu. Bu iki koşu performans ölçümü için kullanılmaz.
- AdMob Avrupa mesajı iki Dragon Kebab uygulaması için yayımlandı. AEA, Birleşik Krallık ve İsviçre hedefleniyor. İngilizce varsayılan, Türkçe ek dil. İzin, ret ve tercih yönetimi açık. İki platforma aynı gizlilik bağlantısı eklendi. ABD eyalet mesajı da iki uygulama için geçerli eyaletlere İngilizce yayımlandı. Konsolda her iki mesajın durumu **Yayınlandı**. SDK'nın fiziksel cihazda form gösterimi ayrıca doğrulanacak. [AdMob Gizlilik ve Mesajlaşma](https://admob.google.com/v2/privacymessaging)
- Google Play Takosware hesabında Dragon Kebab kaydı bulunmadı. Yeni ücretsiz oyun formu İngilizce olarak dolduruldu. `com.taopato.dragonkebab` adı kullanılabilir. Google'ın geliştirici politikası ve ABD ihracatı beyanları hesap sahibini bekliyor. Apple hesabı Chrome'da giriş ekranı gösteriyor. Yaş derecelendirmesi, App Privacy ve sürüme yapı bağlama bu oturum açıldığında devam edecek.

- **Android üretim adayı.** `4cfe150` ile 1.0.0 / kod 2, min API 26, hedef API 36 ve ARM64. AAB gerçek yükleme anahtarıyla imzalı. Bundletool 1.18.3 doğrulaması, JAR imzası, 16 KB AAB yapılandırması ve altı ARM64 ELF hizalaması geçti. AAB'den üretilen QA APK'sı Android 35/GLES 3.1'de açıldı, 197 altın ve 37 elmaslık eski kaydı korudu. Temiz kurulumda İngilizce öğretici ve başlangıç kaydı açıldı. Fiziksel ARM64 ve varsayılan Vulkan yolu açık.
- **iOS devamı.** `4cfe150` ile 1.0.0 yapı `1797516485` TestFlight işinde. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/50072446920)
- Görsel tekrar koşusunda sıfır takılma, 25 yemek, 7 ayran ve 2 kervan. Bir kervan müşterisi yalnızca iki ayran beklerken tamamlanan kebap satırının gizlendiği görüldü. Kanıt `Artifacts/shots/handoff-order-evidence/capture/f00187.png`.

## 13. Kapalı test ve son kalite denetimi · 23 Aralık 2026

Tarık iki oyunun testten sonra isteğe bağlı reklamlarla yayınlanmasını istiyor. En son kervan çekiminde HUD ve aktif siparişler okunabiliyor; bir diğer eski çekimde sipariş kartı ekran kenarına taşmış. Gerçek telefonun dar ve geniş portre boyutlarında kamera yürüyüşü, büyük müşteri kuyrukları ve öğretici yeniden izlenmeli. Beş bölgenin tamamı, kayıt dönüşü ve ilk on dakikada reklam izlemeden ilerleme cihazda kabul edilecek.

Tarık uluslararası yayın adının İngilizce olmasını istedi: [mağaza metinlerinde](MAGAZA.md) her iki yerelleştirmede **Dragon Kebab Tycoon** kullanılır. Unity'deki kısa İngilizce ürün adı Dragon Kebab ve mevcut paket kimliği korunur. İngilizce + Türkçe oyun dili cihazda test edilir.

| Öncelik | İş ve kabul | Durum |
| --- | --- | --- |
| 1 | Kapalı test için gerçek yükleme anahtarıyla, development olmayan, Google örnek reklam birimli AAB; sürüm kodu en az 3. | Derleme girişi ve reklam seçimi eklendi; paket doğrulaması açık. |
| 2 | Ödüllü reklam yüklenirse tek ödül; kapatılır veya yüklenmezse ödül yok ve oyun devam eder. UMP tercih ekranı erişilebilir. | Cihaz doğrulaması açık. |
| 3 | İlk 10 dk temiz kayıt, müşteri/avcı takılmaması, ayran ve kebap siparişleri, beş bölgede kamera ve portre arayüzü. | Önceki Windows otomasyonları başarılı, son fiziksel cihaz kabulü açık. |
| 4 | Google Play oyun kaydı, içerik/reklam/veri beyanları, kapalı test katılım bağlantısı; Testers Community'ye test görevleri. | Konsoldaki son kayıt durumu doğrulanacak. |
| 5 | 12/14 gün test ve geri bildirim düzeltmeleri sonrası gerçek reklamlı üretim AAB (kod en az 4), iOS son inceleme. | Açık. |

[Play kapalı test koşulları](https://support.google.com/googleplay/android-developer/answer/14151465) · [AdMob örnek reklamlar](https://developers.google.com/admob/unity/test-ads)

- Güncel kodla Unity EditMode **58/58 geçti** (`Artifacts/logs/release-audit-20261223-retry.xml`). İlk denemede IL Post Processor bağlantısı takıldı, yeniden deneme başarılı. Fiziksel cihaz ve imzalı kapalı test AAB'si doğrulaması ayrı.
