# Dragon Kebab — Tür analizi, oynanış testi ve yol haritası

> TestFlight 1.0.0 güncel altın, personel, av ve içecek kuralları [Profesyonel Oyun Planı §7](PROFESYONEL_OYUN_PLANI.md#7-son-testflight-geri-bildirimi--uygulama-sırası) ve `Core/Balance.cs` içindedir. Bu belgedeki eski denge tabloları başlangıç tasarımını kaydeder.

Tarih: 2026-12-11. Yazan: Claude. Okuyanlar: Tarık ve Codex.

Kuralların tek kaynağı hâlâ `docs/OYUN_TASARIMI.md`. Bu belge şunları anlatır: türdeki başka oyunlar ne yapıyor, kendi oynanış testimde ne gördüm, ne eklenmeli, ne çıkarılmalı, diğer bölgeler nasıl farklılaşmalı.

---

## 1. Türdeki oyunlar ne yapıyor

Bizim tür **idle arcade**. Burger Please, Pizza Ready, My Perfect Hotel ve benzerleri bu türde. Oyuncu tek parmakla yürür, ürünü sırtında taşır ve dizer, para toplar, kesik çizgili alana basarak bir şey açar. Sonra işçi tutar ve iş kendiliğinden döner.

Bu oyunlarda ortak olan ve bizde de olması gerekenler:

| Kural | Neden | Bizde durum |
|---|---|---|
| Karakter hiçbir şeye "takılmaz". İşçiler ve müşteriler oyuncunun içinden geçer. Duvarlar ve büyük binalar dışında her şey yürünebilir. | Başparmakla ince ayar yapılamaz. Takılmak türün en sık kötü yorumlarından biri. | **Bu sürümde düzeltildi** (§2) |
| Bırakma ve alma alanları büyüktür. Oyuncu alanın kenarına değse bile iş olur. | Telefonda "tam üstünde dur" yapılamaz. | **Bu sürümde büyütüldü** |
| İşçiler en çok ihtiyaç olan yere gider. Boş rafı olan tezgâh önce dolar. | Oyuncu otomasyonu "akıllı" görmek ister. Aptal işçi, satın almayı boşa harcanmış hissettirir. | **Bu sürümde düzeltildi** |
| Yerde bırakılan ürün sonsuza kadar durmaz. | Ekranın kirlenmemesi ve "acele et" hissi için. | **Bu sürümde eklendi**: 30 sn, son 6 sn yanıp söner |
| Her 30–60 saniyede yeni bir hedef açılır. | Tutunma (retention) bundan gelir. | Var. İlk açılış yavaş (Codex ölçtü). Denge turu gerekiyor. |
| Reklam yalnızca isteğe bağlıdır (2x kazanç, bedava yükseltme). Zorunlu reklam azdır. | Bu tür oyunlarda en sık şikâyet "çok fazla reklam". | Bizde yalnız ödüllü reklam var. Böyle kalsın. |
| Bir bölge bitince yeni bölgeye geçilir. Yeni bölge yeni bir mekanik getirir ama çekirdek döngü aynı kalır. | Sektör analizleri, etkinliklerin ve yeni bölgelerin tamamen yeni oyun değil, aynı döngünün farklı ayarı olmasını öneriyor. | Harita hazır. Bölgeler §4'te. |
| Ayarlar sade olur: ses, titreşim, dil, gizlilik. Düğmeler büyük olur. | Apple en az 44 pt dokunma alanı önerir. | **Bu sürümde yenilendi** |

Bu türdeki oyunlara yapılan eleştirilerde iki şey öne çıkıyor:
- Yükseltme fiyatları hızla artıyor ve oyun bir noktada "duvara" dayanıyor.
- Yeni içerik azalınca oyuncu bırakıyor.

Bizim cevabımız: her bölgenin kendine özgü bir mekaniği (soğuk, sıcak, su) ve sonunda bir patron dalgası olsun.

---

## 2. Kendi oynanış testim ve düzeltilenler

### 2.1 Takılma sorunu: kök neden

Üç ayrı sebep vardı:

1. **Yol haritası her engeli 32 cm şişiriyordu.**
   - Kod yeri: `NavMeshAreas.asset`, `agentRadius 0.32`.
   - İki ızgara arasında 99 cm boşluk vardı. Şişirince yürünebilir yer 35 cm'e iniyordu, bu yüzden geçilemiyordu.
   - Düzeltme: yarıçap 0,22'ye indirildi. Izgaralar 3,2 m yerine 3,9 m arayla dizildi.
2. **Yerdeki küçük taşlar da engel sayılıyordu.**
   - Kod yeri: `BlockScenery`, bütün `rock*` modelleri.
   - Düzeltme: artık yalnızca büyük kayalar (boy ≥ 0,9 m), ağaç gövdeleri ve çeşme engel.
3. **Oyuncu ve bütün insanlar birbirinden kaçıyordu.**
   - Yürüme sistemi (NavMesh kalabalığı) ajanları birbirinden itiyordu. Oyuncu da ajan olduğu için aşçıya, komiye ya da kuyruktaki müşteriye çarpınca itilip duruyordu.
   - Düzeltme: insanlar birbirinin içinden geçiyor. Bu türdeki oyunların hepsinde böyle. Yalnız ejderhalar birbirini itmeye devam ediyor.

Ölçüm: oyuncunun başparmakla yaptığı gibi joystick'i düz tutan bir test yazıldı (`--walk`). Rota iki ızgara aralığından, ızgaraların önünden ve ormanın içinden geçiyor. Bütün noktalara ulaşıldı. Tek engellenen nokta et deposunun gövdesi, o da gerçek bir engel.

### 2.1b Beş dakikalık kayıtlı oynanış (otomatik oyuncu, sıfır kayıt)

Video: `Artifacts/rec/play5b-out/video.mp4`. Kareler her 0,5 saniyede alındı. 5 saniye arayla seçilen kareler `sheetNN.png` dosyalarında.

| Ölçü | İlk kayıt | Düzeltmelerden sonra |
|---|---|---|
| Takılma (joystick basılı ama karakter ilerlemiyor) | 0 | 0 |
| Nesnenin içinde kalma | 0 / 16.910 örnek | 0 / 9.112 |
| Satılan ürün (5 dk) | 38 | 42 |
| Kızıp giden müşteri | 12 | **1** |
| Mutlu seri | 0 | ×8 |
| Her şey açıkken arabalı servis | 0 sipariş (tepsi ayranla doluydu) | 6 sipariş, tezgâhta 44 ürün |

Kayıtta görülen ve düzeltilen sorunlar:
- **Kasiyer yokken müşteriler kızıp gidiyordu.** Oyuncu aynı anda avlanıp, pişirip satamaz. Artık müşteriler kasiyer gelene kadar beklemeye devam ediyor.
- **Kuyruğun sonundakiler de sabır kaybediyordu.** Altı kişilik kuyruk yaklaşık 15 ürün istiyor, tek oyuncu ise dakikada yaklaşık 10 ürün yetiştirebiliyor. Bu yüzden sondakinin sabrı ne yapılırsa yapılsın bitiyordu. Artık yalnız ön iki müşterinin sabrı azalıyor.
- **Arabalı servis tepsisi ayranla doluyordu.** Tepsi 24 ürün alıyordu ve tamamı ayranla dolunca kebaba yer kalmıyordu, arabalar bekliyordu. Artık tepside en fazla 6 ayran olabiliyor.
- **Kuyruktaki sipariş balonları üst üste biniyordu.** Artık yalnız ilk üç müşterinin balonu görünüyor ve arkadakilerin balonu daha küçük.
- **Kamera tezgâhı ve ızgarayı birlikte göstermiyordu.** Görüş alanı yaklaşık %13 genişletildi.

Hâlâ açık olan denge notu: 5 dakikada yalnız 3 açılış yapılıyor (2. ızgara, demirci, kasiyer). Otomatik oyuncu parasını demircide harcıyor ve gerçek oyuncu da muhtemelen aynısını yapar. §3'teki görev çubuğu, oyuncuyu bir sonraki açılışa yönlendirmek için en iyi çare.

### 2.2 Alanlar

| Alan | Önce | Şimdi |
|---|---|---|
| Pişir karesi | 1,4 × 1,4 m | 2,0 × 2,0 m |
| Kasa karesi | 1,7 × 1,7 m | 2,1 × 2,1 m |
| Halka alanlar (et bırak, ürün al, tezgâh stoğu, depo) | yarıçap 0,95 m | 1,2 m |
| Para toplama ve yükseltme çadırı | yarıçap 1,05 m | 1,3 m |
| Yerden eşya alma mesafesi | 1,4 m | 1,6 m |

Çeşme, üçüncü aşçının açılış alanının üstündeydi. Çeşme kenara taşındı.

### 2.3 İşçiler

- **Servis komisi:**
  - Eskiden her komi tek bir yere bağlıydı: biri tezgâha, biri arabalı servis penceresine. Bu yüzden bir satış yeri dolup taşarken öteki boş kalıyordu.
  - Şimdi her komi iki satış yerini de değerlendiriyor ve rafı en boş, siparişi bekleyen yere taşıyor.
  - Başka bir kominin yolda taşıdığı ürünü dolu sayıyor, böylece iki komi aynı rafa koşmuyor.
  - Raf doluysa elindekini öteki satış yerine götürüyor.
- **Erzak komisi:**
  - Diğer erzak komilerinin taşıdığı eti hesaba katıyor.
  - Aşçısı olan ızgaraya öncelik veriyor. Aşçısız ızgaraya giden et, oyuncu pişirene kadar orada bekliyordu.

### 2.4 Ayarlar ve dokunma

- Sağ üstteki menü ve harita düğmeleri büyüdü: 86'dan 120 birime. Dokunma alanı çevresinde 28 birim pay var. Telefonda yaklaşık 44 pt ediyor.
- Menü artık ekranın ortasında açılan büyük bir **Ayarlar** sayfası. Oyun arkada duruyor. Satırlar şunlar:
  - Ses (açık ya da kapalı, kayıtta saklanıyor);
  - Dil;
  - Reklam gizliliği (gerekiyorsa);
  - İlerlemeyi sıfırla (iki kez dokunma ister, ikinci dokunuşta kırmızı olur);
  - büyük bir **Kapat** düğmesi;
  - sürüm numarası.
- Panelin dışına dokununca sayfa kapanıyor.

### 2.5 Ad

- Telefonda görünen ad iki dilde de **Dragon Kebab**. "Dragon Kebab Tycoon" ana ekranda "Dragon Keba…" diye kesilir.
- App Store'daki ad **Dragon Kebab Tycoon** olabilir; ana ekrandaki adla aynı olmak zorunda değil.

---

## 3. Ne eklemeli, ne çıkarmalı

### Eklenmeli (önem sırasıyla)

1. **İş yükseltmeleri tek yerde (İK masası).**
   - Komilerin hızı, taşıma kapasitesi ve sayısı bugün demirci çadırına dağılmış.
   - Türdeki oyunlarda bunlar ayrı bir "çalışanlar" masasında toplanır. Oyuncu "işçimi geliştiriyorum" diye net görür.
2. **Kasa yığını dolunca "taşma" hissi.**
   - Para kulesi büyüyünce gözle görülür bir yükseklik olsun.
   - Oyuncuyu toplamaya çağıran hafif bir parıltı eklensin.
3. **Günlük dönüş ödülü.** Ertesi gün açınca çevrimdışı kazanç kartı çıksın: "Reklam izle, 2 katını al." Tasarım belgesinde §9'da zaten var.
4. **Görev çubuğu.**
   - Ekranın üstünde tek satır hedef olsun, örneğin "3 Adana sat" ya da "Kuleyi aç".
   - Bitince küçük bir para ödülü versin.
   - Bugünkü öğretici okları ilk dakikalardan sonra bitiyor; sonrası için yön lazım.
5. **Ses ve titreşim.** `Haptics.Light` şu an boş. iOS'ta gerçek hafif titreşim eklensin, ardından Ayarlar'a "Titreşim" satırı eklensin.
6. **Bölge sonu.**
   - Codex adım 10: patron dalgası yenilince `Regions.Complete("forest")`.
   - Haritada sonraki ada açılsın.

### Çıkarılmalı ya da sadeleştirilmeli

1. **Ayran müşterisi ve ayran sırası.** İkinci ürün iyi, ama ayran ilk 10 dakikada oyuncuya bir taşıma işi daha ekliyor. Ayran, servis komisi açılınca gelsin.
2. **Arabalı servisin erken açılması.** Arabalı servis 600'e açılıyor, bu noktada oyuncunun ilgisi zaten iki tezgâha bölünüyor. Bölgenin son açılışı olsun: hem "son büyük hedef" olur hem de bölge sonuna yakışır.
3. **"Tezgâh komisi" (eski cook2 kaydı).** Yalnız eski kayıtlarda var. Yeni oyuncu görmüyor. İleride kaldırılabilir.
4. **Ekranda aynı anda çok yazı.** İpucu satırı, dalga sayacı, seri ve 2x düğmesi üst üste geliyor. İpucu satırı yalnız öğretici sırasında görünsün, sonra yerini görev çubuğu alsın.

---

## 4. Diğer bölgeler: her biri bir mekanik

Ortak kural: çekirdek döngü aynı kalır (avla → depola → pişir → sat → aç). Her bölge döngüye **tek bir yeni kural** ekler ve yeni bir et türü, yeni bir tarif getirir. Bölgeye girince köy sıfırdan kurulur. Silah ve sırt sepeti gibi oyuncu yükseltmeleri kalır, yapılar sıfırlanır. Haritadaki hazine sandığı geçişin ödülüdür.

### 4.1 Buz Geçidi: ısınma (Tarık'ın fikri)

- **Yeni kural, soğuk:**
  - Köyün ortasında büyük bir **ocak (mangal ateşi)** var. Ateşin bir "odun" göstergesi bulunur.
  - Ateşin ısıttığı çember içinde her şey normal çalışır.
  - Çemberin dışında:
    - oyuncunun yanında bir "üşüme" çubuğu dolar;
    - dolunca oyuncu yavaşlar (bayılmaz);
    - işçiler yavaşlar;
    - ızgaralar %50 yavaş pişirir.
- **Odun:**
  - Köy çevresinde karlı çam ağaçları var. Oyuncu ağaca yaklaşınca kılıçla keser, et düşmesi gibi odun düşer.
  - Odun sırta yığılır ve ocağın "odun" halkasına bırakılır.
  - Ateş her 3 saniyede 1 odun yakar.
  - Ateş ne kadar doluysa ısı çemberi o kadar geniştir: 4 m'den 9 m'ye kadar.
- **Açılışlar:**
  - **Oduncu** (yeni işçi): ağaç keser, oduncu deposuna taşır.
  - **Odun komisi:** depodan ateşe taşır. Erzak komisinin kopyası.
  - **Isıtıcı mangallar:** her ızgaranın yanında küçük bir ateş. O ızgarayı soğuktan korur.
- **Yeni et ve tarif:** buz ejderi eti → **Buzlu Şiş** (soğuk içecekle birlikte satılır).
- **Görsel:** kar parçacıkları, mavi sis, ateş çemberinin zemini sıcak turuncu. Haritadaki buz adası için bu renkler hazır.
- **Neden iyi:** odun taşıma bizim et taşıma sistemimizle aynı (ItemStack + Zone + porter). Yeni kod az, yeni his çok.
- **Durum (2026-12-12, 0f27958):** uygulandı — World/Warmth.cs. Farklar: odun komisi yerine oduncu ateşe kendisi taşır; ısıtıcı mangallar tek açılış ("Izgara Mangalları"); üşüme yalnız köy içinde. Bu ilk iklim commit'inde tarif yoktu. Sonraki `9ccf478` bölgesel Buzlu Şiş tarifini ortak et akışına bağladı. Ayrı buz eti stokta tutulmuyor.

### 4.2 Ateş Vadisi: sıcak ve lav

- **Yeni kural:** lav çatlakları zamanla parlar ve 2 saniye yanar. Üstünde duran oyuncu ya da işçi hasar alır. Izgaralar lav ısısıyla **iki kat hızlı** pişirir, ama ızgara çevresinde zaman zaman alev püskürür ve bina 5 sn kapanır.
- **Açılış:** **Su kuyusu ve kova komisi.** Yanan binayı söndürür, kapanma süresini kısaltır.
- **Yeni et ve tarif:** ateş ejderi eti → **Ateşli Dürüm**, yüksek fiyatlı.
- **Durum (2026-12-12, 426376d):** uygulandı — World/Volcano.cs. Farklar: lav çatlakları yalnız ormanda (köy lojistiği bozulmasın), ızgara ×2 yerine ×1,4; alev 10 sn ve oyuncu yanında durarak söndürür. Bu ilk iklim commit'inde tarif yoktu. Sonraki `9ccf478` iki etle çalışan Ateşli Dürümü ekledi. Ayrı ateş ejderi eti stokta tutulmuyor.

### 4.3 Çöl Kervanı: su ve kervan siparişi

- **Yeni kural:** müşteriler kervanlarla gelir. Bir kervan 4–6 kişilik **toplu sipariş** verir, sabrı uzundur, bahşişi büyüktür. Ayran burada **zorunlu**: susuz müşteri yarı sabırla gelir.
- **Açılış:** **Pınar ve testi komisi.** Ayran makinesi pınar olmadan dolmaz.
- **Yeni et ve tarif:** kum ejderi eti → **Çöl Lahmacunu**.
- **Durum (2026-12-12, 2e13db8):** uygulandı — World/Desert.cs. Farklar: ayran zorunlu değil; sıcak sabrı %25 hızlı bitirir, "Vaha Pınarı" bunu kaldırır ve ayranı hızlandırır; kervan tek tüccar + büyük sipariş. Bu ilk iklim commit'inde tarif yoktu. Sonraki fırın zinciri Çöl Lahmacunu üretim ve satışını ekledi. `9dc39ba` koşusunda 10 porsiyon üretildi, 7'si satıldı.

### 4.4 Ejder Dağı: final

- **Yeni kural:** üç taraftan dalga gelir ve yeni bir patron, Ejder Kral, ortaya çıkar. Savunma ağırlıklı bölge.
- **Ödül:** "Altın Ocak". Bütün bölgelerde kalıcı +%10 gelir sağlar.
- **Durum (2026-12-12, 8f8fa2e):** uygulandı — World/Peak.cs. Farklar: dalgalar üç taraftan değil kuzeyden ama %40 büyük ve %30 sık; ek açılış Ejder Balistası; Altın Ocak kebap fiyatına ×1,1.

### Uygulama sırası önerisi

1. Bölge bitişi (Codex adım 10), harita ve sandık. Zaten hazır.
2. `RegionTheme` ile köyün renk ve ağaç setinin değişmesi. Haritadaki `Palette` yeniden kullanılır.
3. **Buz Geçidi'nin ısınma kuralı.** En özgün ve en ucuzu.
4. Ateş Vadisi, Çöl, Dağ.

---

## 5. Test komutları (yeni)

- Başparmak testi:
  ```
  bash tools/play.sh walk1 -- --fresh --unlock-all --skip-tutorial --player 2.35,1 --walk "x,z;x,z;..." --quit-after 60
  ```
  Kayıtta `[Dev] walk N reached|BLOCKED` satırlarına ve `[Dev] stuck` satırlarına bak.
- 5 dakikalık video kaydı:
  ```
  bash tools/play.sh play5 -- --fresh --autoplay --record "<mutlak yol>\Artifacts\rec\play5@0.5" --quit-after 300
  ```
  Ardından videoyu birleştir:
  ```
  ffmpeg -framerate 8 -i f%05d.png -pix_fmt yuv420p play5.mp4
  ```
  `tools/play.sh` için süre sınırı `PLAY_TIMEOUT=420` ile uzatılır.
- Çıkış satırında yeni alanlar var: `stuck=` (takılma sayısı), `spoiled=` (bozulan et), `driveSold=`, `porters=`.

Kaynaklar:
- [Burger Please analizi (Udonis)](https://www.blog.udonis.co/mobile-marketing/mobile-games/burger-please)
- [Burger Please rehberi (LevelWinner)](https://www.levelwinner.com/burger-please-guide-tips-tricks-strategies/)
- [Gold & Goblins: canlı içerik ve tutunma (PocketGamer.biz)](https://www.pocketgamer.biz/deconstructing-a-100m-idle-game-what-5-years-of-gold-and-goblins-reveals-about-live-ops-and-retention/)
- [Idle oyunlarda oyuncuyu geri getirmek (GameAnalytics)](https://www.gameanalytics.com/blog/how-to-keep-players-engaged-and-coming-back-to-your-idle-game)
- [Idle oyun yapımı (Adjust)](https://www.adjust.com/blog/how-to-make-an-idle-game)
- [Icy Village: Survival Idle (App Store)](https://apps.apple.com/us/app/icy-village-survival-idle/id6470175895)
- [Frozen City (App Store)](https://apps.apple.com/za/app/frozen-city/id1637040599)
- [WinterCraft: Forest Survival (App Store)](https://apps.apple.com/us/app/id1671418039)

## 6. 12 Aralık uygulama devri

Bölge kimlikleri, yeni tarifler, ilk 10 dakika, elmas ekonomisi ve yayın kabul ölçütleri [Bölgeler ve elmas](BOLGELER_VE_ELMAS.md) belgesine taşındı.

- `4de6f4a` · Bölgelere göre av sayısı, kuyruk, tezgâh ve mangal yerleşimi, araç girişi, aşçı görünümü ve silah ailesi. Ejder Dağı dalgalarında iki yan giriş. Yeni kaydın dili İngilizce. 36 EditMode testi ve beş Windows koşusu geçti.
- Claude yapısı `1797032053` Apple'da VALID oldu ve Ejderha Ic Test grubuna eklendi. Uygulama ikonu `e17e4ac` ile yenilenmişti.

- `9ccf478` · Orman ve Çöl'de doğu avlusu, taş fırın ve hamur tezgâhı. Yürüyüş testi x=12,7 noktasına ulaştı. 37 EditMode testi, Orman ve Çöl koşularında hamurlu tarif üretimi ve 10 dakika açılış koşusu tamamlandı. 120 satış, 5 ayrılan müşteri, 7 açılış. Ürün sayımında fark yok.
