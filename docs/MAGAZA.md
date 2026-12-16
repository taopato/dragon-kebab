# Dragon Kebab mağaza metinleri

## English

**App name** · Dragon Kebab

**Subtitle** · Hunt, cook and grow

**Short description** · Hunt dragons, run your kebab stall and grow a village worth defending.

**App Store keywords** · dragon,kebab,cooking,tycoon,village,grill,restaurant,defense,idle,simulation

**Description**

Your first dragon kebab starts at a single grill. Hunt for ingredients, bring meat back to the village and serve hungry customers. Use your earnings to hire cooks, cashiers, carriers and fighters. Keep an eye on the gate while the team keeps the orders moving.

Build up five villages, each with its own challenge. Keep the bonfire fed in Frost Pass, watch for flare-ups in Fire Valley and prepare for a caravan in the desert. Open a stone bakery, serve mixed orders, defend your walls and face the Dragon King.

Unlock chef hat colors, collect raid loot and earn stars for each region. Dragon Kebab can be played offline. Optional video rewards require an internet connection.

## Türkçe

**Uygulama adı** · Ejderha Kebapçısı

**Alt başlık** · Avlan, pişir ve büyüt

**Kısa açıklama** · Ejderha avla, kebabını pişir ve savunmaya değer bir köy kur.

**App Store anahtar kelimeleri** · ejderha,kebap,köy,av,ızgara,restoran,savunma,simülasyon,yemek

**Açıklama**

İlk ejderha kebabın tek bir ızgarada pişer. Avladığın ejderhaların etini köye taşı, kebapları pişir ve sıradaki müşterilere servis et. Kazandığın altınla aşçı, kasiyer, komi ve savaşçı al. Ekip siparişlerle ilgilenirken sen de köyün kapısını savun.

Beş köyün her birinde başka bir zorluk seni bekliyor. Buz Geçidi’nde ateşi besle, Ateş Vadisi’nde alevlenen ızgaraları söndür ve çölde kervana hazırlan. Taş fırını aç, karışık siparişleri tamamla ve Ejder Kral’la yüzleş.

Şef şapkalarının renklerini aç, dalga ganimetlerini topla ve her bölgede yıldız kazan. Ejderha Kebapçısı çevrimdışı oynanabilir. İsteğe bağlı video ödülleri internet bağlantısı gerektirir.

## Yayın bağlantıları

- [Oyuncu desteği · EN](https://taopato.github.io/dragon-kebab/support.html#english)
- [Oyuncu desteği · TR](https://taopato.github.io/dragon-kebab/support.html#turkce)
- [Gizlilik politikası](https://taopato.github.io/dragon-kebab/privacy.html)
- [Apple gizlilik bilgileri](https://developer.apple.com/help/app-store-connect/manage-app-information/manage-app-privacy/)
- [Google Play veri açıklaması](https://developers.google.com/admob/unity/privacy/play-data-disclosure)

## 1.0.0 mağaza inceleme hazırlığı

- **İnceleme notu (EN).** No account is required. To play, follow the tutorial arrow to hunt, take meat to the grill and stand in the outlined work area. Carry the cooked food to the counter and stand in the checkout area. The map button opens the five-village progression. Optional rewarded video requires a network connection. Progress is stored locally.
- **Ekran görüntüleri.** Önceki devir arşivinde TR ve EN için 6,9 inç 1320×2868, 6,5 inç 1284×2778, Play 1080×1920 ve Play 1024×500 öne çıkan görselleri mevcut. Çıkış adayıyla karşılaştırırken kıyafet, HUD ve harita metni değişikliklerini kontrol et.
- **Apple.** Doğrulanmış yapıyı 1.0.0 kaydına bağla. Yaş derecelendirmesi formunda stilize ejderha dövüşü ve reklamları uygulamanın davranışına göre beyan et. App Privacy, inceleme iletişim bilgisi ve destek bağlantısı mağaza kaydında doldurulur. [Apple inceleme gönderimi](https://developer.apple.com/help/app-store-connect/manage-submissions-to-app-review/submit-an-app)
- **Google Play.** Paket adı `com.taopato.dragonkebab`, hedef API 36, minimum API 26. Play App Signing'de kayıtlı yükleme anahtarıyla imzala. Uygulama içeriği, reklam beyanı, IARC derecelendirmesi, hedef kitle ve Data safety formlarını doldur. Hesapta üretim erişimine bağlı kapalı test gereksinimi varsa Play Console'daki koşulu tamamla. [Play imzası](https://developer.android.com/studio/publish/app-signing) · [Play test erişimi](https://support.google.com/googleplay/android-developer/answer/14151465) · [Data safety](https://support.google.com/googleplay/android-developer/answer/10787469)
- **Veri akışı envanteri.** Oyun hesabı, bulut kaydı ve 1.0.0 uygulama içi satın alma bulunmuyor. Oyun ilerlemesi, tercihler ve ödüller yerel. Google Mobile Ads ve UMP etkin. SDK veri kullanımı için reklam kimliği, ağ adresi, reklam etkileşimi ve tanılama boyutlarını platform formunda yayınlanan SDK sürümü ve reklam hesabındaki ayarlarla karşılaştır. Android manifestinde AD_ID izni var. [Google iOS açıklaması](https://developers.google.com/admob/ios/privacy/data-disclosure) · [Google Android açıklaması](https://developers.google.com/admob/android/privacy/play-data-disclosure)

### Android paketleri

Unity'de **Ejderha → Build → Android App Bundle (Play upload)** veya batch modunda `DragonKebab.EditorTools.Builds.BuildAndroidStoreBundle` kullan. `DK_ANDROID_UPLOAD_KEYSTORE` hesabın mevcut yükleme anahtarının mutlak yolu, `DK_ANDROID_UPLOAD_ALIAS` anahtar takma adı. Keystore ve anahtar parolaları sırasıyla `DK_ANDROID_UPLOAD_STORE_PASSWORD` ve `DK_ANDROID_UPLOAD_KEY_PASSWORD` ortam değişkenlerinden okunur. Dört değeri de işlem ortamında sağla. Anahtar ve parolalar depo dışında kalır. Çıktı `Artifacts/Android/DragonKebab-1.0.0-play.aab`.

Yüklemeden önce `bundletool validate` ile AAB'yi kontrol et. `keytool -printcert -jarfile` çıktısındaki sertifika parmak izini Play Console'daki **yükleme sertifikasıyla** karşılaştır. APK ve test AAB menüleri geliştirme yapısı üretir ve örnek reklam birimlerini kullanır.
