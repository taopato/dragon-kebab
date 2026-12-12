# Dragon Kebab · Bölge çeşitliliği ve sonraki sürüm

> TestFlight 1.0.0 güncel altın, personel, av ve içecek kuralları [Profesyonel Oyun Planı §7](PROFESYONEL_OYUN_PLANI.md#7-son-testflight-geri-bildirimi--uygulama-sırası) ve `Core/Balance.cs` içindedir. Bu belgedeki eski denge tabloları başlangıç tasarımını kaydeder.

12 Aralık 2026. Uygulama durumu için proje defteri §11–13 ve bu belgenin son bölümü. Genel tarif ve savaş kuralları için [Oyun tasarımı](OYUN_TASARIMI.md), önceki gözlemler için [Analiz](ANALIZ_VE_YOL_HARITASI.md).

## Bölge kartları

| Bölge | Tezgâh ve yol | Av ve ekipman | Müşteri ve menü |
| --- | --- | --- | --- |
| Orman Köyü | Ortada hızlı av ve açık avlu. Taş fırın için doğu avlusu açılır. | Mavi raptorlar, ana silah kademeleri, hafif aşçı kıyafeti. | Tek porsiyonla başlayan köylü siparişi. Kebap, ayran ve fırın lahmacunu. |
| Buz Geçidi | Mangal sırası ısı çemberine doğru kademelenir. Kuzeye yakın ateş. | İri buz avı, az küçük av, buz mızrağı, mavi tonlu ekip. | Geçit yolcuları, Buzlu Şiş ve meyve çayı. |
| Ateş Vadisi | Izgaralar koridorun iki yanına ayrılır, servis trafiği batıdan gelir. | Daha sık av, kor palası ve sıcak renkli ekip. | Ateşli Dürüm ve kor şerbeti. Kova taşıma otomasyonu. |
| Çöl Kervanı | Tezgâh kuzeye yaklaşır, uzun sipariş kuyruğu ve ayrı içecek çıkışı. | Küçük ve çevik kum raptorları, kum orağı, kervan kıyafetleri. | Büyük kervan siparişleri, Çöl Lahmacunu ve naneli ayran. |
| Ejder Dağı | Basamaklı ocak sırası, batı servis yolu ve üç saldırı hattı. | Daha az küçük av, daha iri düşmanlar, zirve çekici ve balista. | Kralın Tabağı, dağ balı çayı. Altın Ocak ve sonrasında keşif rotası. |

Ortak save anahtarları ve üretim yuvaları korunur. Bölge değişince ad, görünüm, yerleşim ve müşteri akışı belirlenir. Üç cephe aynı dalga bütçesini paylaşır, Kral kuzeyden gelir. Haritadaki yeni rotalar keşif olarak duyurulur. Oynanabilir bir sahne hazır olduğunda durak eklenir.

## İlk 5–10 dakika

| Süre | Oyuncunun hedefi |
| --- | --- |
| 0–25 sn | Yakındaki ilk avı gör, iki et al, pişir ve bir ürün isteyen ilk müşteriye sat. |
| 25–60 sn | İkinci ızgarayı aç. Bir sonraki hedefi görev çubuğunda göster. |
| 1–3 dk | Kasiyeri al. İlk defa oyuncu yalnızca av ve teslim arasında döner. |
| 3–5 dk | Aşçı ile pişirmeyi devret. Elde edilen geliri gör, paralel işlerin farkını hisset. |
| 5–10 dk | Kule veya bölge aracını al. Ardından komiyle servis zincirini bağla. |
| 10 dk sonrası | Genişleme, yeni tarif ve isteğe bağlı savunma. Her açılım önceki iş yükünü hafifletir veya yeni gelir kaynağı gösterir. |

Ölçüm, taze kayıttan iki ayrı 10 dakikalık koşu ve cihazda elle öğretici. İlk satış, ilk açılım, kasiyer ve aşçı zamanlarını ayrı kaydet. Süre hedeften saparsa önce yürüyüş ve av beklemesini kısalt, ardından fiyatları ayarla. İlk üç dakikada reklam veya mağaza penceresi kendiliğinden açılmaz.

## Genişleme ve fırın zinciri

Orman Köyü'nde taş fırın ve hamur tezgâhı doğu avlusunun yeni üretim işidir. Hamur tezgâhı fırın yakayağına hamur hazırlar. Tarif, bir porsiyon için ayrılmış et ile bir hamuru birlikte tüketir. Çıkış doluysa yeni porsiyon başlamaz. Yangın ve operatör ayrılığı mevcut porsiyonu bekletir. Fırında aşçı olduğunda komi klasik servis halkasını kullanır. Müşteri ürünün stoğunu görüp siparişe dahil eder. İlk aşamada karışık siparişte ana yemek + içecek korunur. Bir sonraki sürümde ana yemek, içecek ve yan ürün satırları ortak sipariş modeli üzerinden eklenir.

Genişleme alanı düğmesi yol ve stok alanını birlikte açar. Bir sonraki arsa ayrı üretim adası, bağımsız stok ve kadro yuvası getirir. Yürünebilirlik, hem açmadan önce hem açtıktan sonra gerçek NavMesh üzerinde doğrulanır.

Dinazorlar zaten raptor ve büyük av olarak bulunuyor. Sonraki kaynak için deri ayrı ürün olur. Basit ilk tarif, deri + altın ile çanta görünümü veya kışlık önlük açar. Deri et zincirine girmez. Av dönüşünde ek rota zorunlu olmaz.

## Elmas ve pazar

- İlk cüzdan 20 elmas. Bölge ödülleri sırasıyla 20, 25, 30, 35 ve 50. Kazanç kimliği sabit, bölge tamamlama ve elmas aynı kayıt işleminde.
- Elmas sayacına dokununca pazar açılır. Elmasla önce kıyafet ve sınırlı üretim hızlandırma alınır. Zorunlu açılışlar, sonraki bölge ve öğretici altın ve oyun yoluyla erişilebilir.
- Satılacak elmas paketleri tüketilebilir mağaza ürünüdür. Önerilen miktarlar 80, 250 ve 650. Fiyat metni StoreKit ve Play Billing ürün bilgisinden gelir. AdMob, isteğe bağlı ve devredilemez oyun içi ödül için kullanılır. [Apple App Review 3.1.1](https://developer.apple.com/app-store/review/guidelines/) · [Google Play ödeme politikası](https://support.google.com/googleplay/android-developer/answer/9858738) · [Google AdMob ödüllü reklam politikası](https://support.google.com/admob/answer/7313578)
- Satın alma kabul akışı: platform işlemi beklemede gelir → sunucu ürün, uygulama, tutar ve işlem kimliğini doğrular → aynı kimliği benzersiz kısıtlı bir kayıtla hesaba ekler → istemci yeni bakiyeyi alır → platform işlemi onaylanır. Tekrar gelen bildirim aynı sonucu döndürür. Yarım kalan işlemler yeniden bağlanınca tamamlanır. İade ve iptaller ayrı işlem olarak uzlaştırılır. Paketler ve gerçek para düğmeleri, iki mağaza sandbox'ı ve sunucu doğrulaması tamamlanınca açılır.
- Cihazdaki oyun ödülleri için sunucu şartı yok. Satın alınan bakiye satışa açılmadan önce kullanıcı hesabı, işlem defteri ve doğrulama hizmeti gerekir. Ticari servis anahtarları istemciye eklenmez.

## Yayın kontrolü

Önceki TestFlight çalışması tamamlandıktan sonra aynı herkese açık depo ve mevcut GitHub Actions üzerinden yeni export. App Store işleme ve iç test grubu erişimi yeşil görüldüğünde tamam sayılır. Android ARM64 APK cihaz testi ve sonrasında Play için AAB, depo dışında saklanan yayın imzasıyla hazırlanır. Üretim mağaza sürümü için iOS ve Android'de temiz kurulum, mevcut kayıt geçişi, gerçek Kral savaşı, haritadan seyahat, reklam ve satın alma sandbox kontrolleri gerekir.

## Uygulama kaydı

Bu bölümde her commit, Unity testi, oynanış çıktısı ve kaldığı yer güncellenir.

- `4de6f4a` · Beş bölgede değişen yerleşim, av, müşteri, araç yolları ve görsel ekipman. 36/36 EditMode. Taze Orman kaydında ikinci ızgara 42. saniye çekiminde açıktı.

- `9ccf478` · Doğu avlusu, taş fırın, otomatik hamur hazırlığı ve bölgesel tarif süreleri. 37/37 EditMode; Orman ve Çöl'de üretim, Orman'da elle yürüyüş rotası. 10 dk açılışta 120 satış ve 5 ayrılan müşteri.

- `9dc39ba` · Elmas pazarı ve tek seferlik bölge ödülleri. 39/39 EditMode. Kral normal savaşta yenildi, haritadaki GO eylemi Buz Geçidi'ne taşıdı ve 40 elmas korundu. Çöl'de 10 lahmacun üretildi, 7'si satıldı. Ejder Dağı sonrası keşif metni haritada doğrulandı.
- **iOS TestFlight `1797034344`** · `9dc39ba` kaynaklı yapı 12 Aralık 03:44 Türkiye saatiyle Apple'da VALID olup Ejderha Ic Test grubuna açıldı. [GitHub Actions](https://github.com/taopato/dragon-kebab/actions/runs/48904693216).

- **Android test APK'sı** · ARM64, hedef SDK 36, alt SDK 26. Altı boyutta uyarlanabilir simge katmanı mevcut Dragon Kebab görselini kullanıyor. APK imzası ve 16 KB ZIP hizalaması doğrulandı. SHA-256 `8dc4f03c01dff67dc32cdd89320ccc12b4a7bef5f433fc71c54a5b159c6cc619`. Android 35 x86_64 emülatöründe ARM64 APK kuruldu; OpenGL ES 3.0 grafik başlangıcı engellendi. Vulkan ve kare zamanlama tanı denemeleri oynanışa ulaşmadı. Fiziksel ARM64 cihaz ve Play yayın AAB doğrulaması açık.

## Sonraki içerik adımları

### Birden fazla yemek içeren sipariş

- Müşteri sıraya girmeden önce tezgâhın satabildiği ve ayrılmamış ürünlerden bir ana yemek seçer. İkinci yemek ancak çalışır iki üretim hattı ve ayrılabilir stok varsa siparişe girer. Kervan büyük siparişi ve ilk müşterinin tek porsiyonu sabit kalır.
- Sipariş satırı ürün kimliği, istenen miktar ve teslim sayısından oluşur. Pişmiş ya da rafta ayrılmış ürün tek kayıtla tutulur. Aynı raftaki ürünü iki sipariş ayıramaz. Sipariş iptal olursa rezervasyon serbest kalır.
- Garson ve kominin önceliği, kasadaki sıranın önünde eksik olan satır, boş raf ve yakın kaynaktır. Kasiyer ürünleri sırayla teslim eder, her siparişin cüzdan ödemesi bir kez doğar.
- Yeni hattın ilk iki siparişi küçük tutulur. Oyuncu yeni tarifi beş ayrı yığına bakmadan, mevcut kasa karesinden öğrenir. Yardımcı işçi gelince yan ürün ihtimali artar.

### Av ve işleme

- Tek av bölgesine bir otçul sürü ve saldırgan raptor türü eklenir. Otçullar kaçıp grupta kalır. Raptor kısa bir hamle yapar ve saldırı öncesi yönünü gösterir. Büyük dinazorların boyu, dönüş süresi ve yaklaşma davranışı bölgeye göre ayarlanır.
- Deri ayrı sayaç ve tezgâhtadır. İlk üretim, yumuşak deri → önlük görünümü. Sonraki üretim, kalın deri → av çantası kapasite geliştirmesi. Deri ile alınan ürünlerin listesi kısa kalır.
- Yeni hasat türü tamamlanma koşulu oldukça önce elde edilebilir bir animasyon ve kısa görevle öğretilir. Hayvan modeli ve ikonu varlık kaynak listesine eklenir.

### Ejder Dağı ötesi

Kaşifler yeni rotaları haritalıyor. İlk aday **Fırtına Adaları**, rüzgârın teslimat yollarını değiştirdiği bir liman. İkinci aday **Sis Bataklığı**, dinozor derisinin açıldığı bir av alanı. Haritada bu rotalar keşif duyurusu olarak görünür. Ada, ilk üretim döngüsü ve bitiş koşulu cihazda test edilince oynanabilir hale gelir. Her yeni rota kendi ilk müşteri türünü, tek yeni tarifi ve tek çevre kuralını getirir.
