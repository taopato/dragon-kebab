# Ejderha Kebapçısı — Oyun Algoritması ve Matematiği

> TestFlight 1.0.0 güncel altın, personel, av ve içecek kuralları [Profesyonel Oyun Planı §7](PROFESYONEL_OYUN_PLANI.md#7-son-testflight-geri-bildirimi--uygulama-sırası) ve `Core/Balance.cs` içindedir. Bu belgedeki eski denge tabloları başlangıç tasarımını kaydeder.

**Sürüm** 1.0 · 11 Aralık 2026, Türkiye saati · Yazan: Claude · Uygulayan: Codex
**Bağlı belgeler** Ortak defter `C:\EvArkadasimProje\GitHubRepos\EJDERHA_KEBAPCISI_PROJE.md` · Codex devir planı `C:\Users\tarik\Documents\Codex\2026-12-11\defter-haz-r-codex-in-benimle\outputs\Ejderha-Kebapcisi-Oynanis-Plani-ve-Devir.md`

Bu belge oyunun **kuralının tek kaynağıdır**. Kodda bir sayı ya da davranış bu belgeyle çelişirse belge geçerlidir. Bu belgede yazmayan bir karar gerekirse Codex durur ve sorusunu defterin §12 bölümüne yazar. Tüm sayılar `Core/Balance.cs` içinde sabit olarak durur. Mantık dosyalarına sayı gömülmez.

Codex devir planındaki §1 (manuel mangal ve kasa), §3 (dalga girişleri), §4 (şehir bitişi ve bölge haritası) ve §5'teki kabul ölçütleri geçerlidir. Bu belge onları sayılarla tamamlar ve işçi, müşteri, savaş, ekonomi, çarpışma, menü ve reklam kurallarını ekler.

---

## 12 Aralık güncellemesi

Bölgesel yerleşim, menü, elmas cüzdanı ve yayın koşullarının güncel kararları [Bölgeler ve elmas](BOLGELER_VE_ELMAS.md) belgesindedir. Bu konularda 12 Aralık kararı geçerlidir. Temel üretim, savunma ve kayıt kuralları aşağıda korunur.

## 0. Tasarım ilkeleri

1. **Kolay ama boş değil.** Oyuncu kaybetmez. Ejderha saldırısı sadece geçici aksama yaratır: yapı birkaç saniye durur, kendini onarır.
2. **Her 30–90 saniyede bir yeni şey.** İlk 10 dakikada en geç 90 saniyede bir açılış ya da yükseltme alınabilir olmalı. Orta oyunda bu süre en fazla 3 dakikaya çıkar.
3. **Her işçi tek iş yapar.** Bir rol açılınca zincirin bir halkası otomatikleşir. Oyuncu hangi halkanın eksik olduğunu yapıların üstündeki simgeden görür.
4. **Darboğaz dolaşır.** Her aşamada zincirin bir halkası en yavaştır. Oyuncu o halkayı güçlendirince darboğaz bir sonrakine geçer. Böylece her alım hissedilir.
5. **Güç hissi.** Silah yükselince önceki ejderhalar tek vuruşta ölür. Oyuncu farkı ilk vuruşta görmeli.
6. **Reklam ödüldür, zorunluluk değil.** Zorunlu reklam yok. Oyuncu ödüllü videoyu sadece kendi isterse izler.

---

## 1. Kaynak zinciri

```text
 Ejderha ──öldür──▶ Çiğ et (yerde)
                        │  Savaşçı toplar (oyuncu da toplayabilir)
                        ▼
                    ET DEPOSU (kiler)
                        │  Erzak komisi taşır
                        ▼
                 Mangal GİRDİSİ (çiğ et yığını)
                        │  Aşçı Pişir karesinde durur
                        ▼
                 Mangal ÇIKIŞI (pişmiş tepsi)
                        │  Servis komisi taşır
                        ▼
                 Tezgâh STOĞU  (+ ayran fıçısı → tezgâh ayran stoğu)
                        │  Kasiyer Kasa karesinde satar
                        ▼
                 Müşteri öder ──▶ PARA YIĞINI ──oyuncu toplar──▶ cüzdan
```

| Halka | İşi yapan rol | Oyuncu bu halkayı yapabilir mi? |
|---|---|---|
| Avlama ve eti depoya taşıma | Savaşçı | Evet. Oyuncu eti depoya **ya da doğrudan** mangal girdisine bırakabilir. |
| Depodan mangala taşıma | Erzak komisi | Evet |
| Pişirme | Aşçı (mangal başına bir) | Evet. Oyuncu Pişir karesinde durur. |
| Mangaldan tezgâha taşıma | Servis komisi | Evet |
| Satış | Kasiyer (tezgâh başına bir) | Evet. Oyuncu Kasa karesinde durur. |
| Parayı toplama | Sadece oyuncu | Bilerek oyuncuya bırakıldı: para toplamak türün en tatmin edici anı. |

**Et deposu** kışla ile birlikte açılır, ızgaraların kuzeyinde, surun içinde durur. Kapasitesi 40 çiğ et (+20 her depo seviyesinde). Depo doluysa savaşçı eti sırtında tutar ve depo yanında bekler. Et kaybolmaz.

**Ürünün korunması kuralı.** Hiçbir aktarımda ürün kaybolmaz ya da çoğalmaz. Ürün fiilen bir yığından çıkıp diğerine girdiği anda sayılır. Rezervasyon sadece hedef seçimine yarar, sayıyı değiştirmez. Test: zincir boyunca `avlanan et = depo + girdiler + pişirilmiş (et cinsinden) + yerde + sırtlarda` eşitliği her saniye korunur.

---

## 2. Roller ve davranış algoritmaları

Bütün işçiler aynı iskeleti kullanır:

```text
loop her 0.25 sn:
    if Bayıldı: bekle (savaşçı 5 sn) → kışlada doğ
    if Görev yeri yanıyor: GüvenliNoktayaGit, yangın bitene kadar bekle
    durum makinesini çalıştır (aşağıda role göre)
    üstündeki simgeyi güncelle (bekleme nedeni varsa)
```

Ortak sayılar:

| Değer | Taban | Yükseltme |
|---|---|---|
| İşçi yürüme hızı | 3.6 m/sn | **Personel Hızı** +%10 / sv, 5 sv |
| İşçi taşıma kapasitesi | 4 | **Personel Çantası** +1 / sv, 4 sv |
| Aktarım aralığı | 0.08 sn / ürün | — |
| Hedef seçme aralığı | 0.25 sn | — |

### 2.1 Savaşçı

**Tek işi:** ejderha avlayıp etini depoya getirmek. Dalga gelince savunmaya geçer.

| Değer | Taban | Not |
|---|---|---|
| Can | 60 | Bayılırsa 5 sn sonra kışlada doğar, sırtındaki et yere düşer |
| Hasar | 2 / 0.55 sn | **Savaşçı Gücü** +1 / sv, 4 sv |
| Avlayabildiği ejderha | Kademe ≤ 1 | **Savaşçı Zırhı** sv 1: kademe 2 (Derin Orman) |
| Taşıma | 5 et | Personel Çantası bunu da +1 artırır |

Durum makinesi:

```text
BOŞTA (kışla önünde)
  → dalga aktifse: SAVUNMA
  → sırtı doluysa ya da (sırtında et var ve hedef yok): TESLİM
  → hedef seç: avlanabilir, en yakın, en fazla 2 savaşçının hedeflediği ejderha
       bulunursa: AV
AV
  → hedefe yürü, menzil 1.7 m içinde vur
  → ejderha öldü: TOPLA
  → hedef kayboldu ya da 12 sn'de ulaşılamadı: BOŞTA
TOPLA
  → 4 m içindeki yerdeki eti sırayla al (kapasite kadar)
  → bitti: sırt doluysa TESLİM, değilse BOŞTA (yeni av)
TESLİM
  → et deposuna yürü, aktar
  → depo doluysa: depo yanında bekle ("Depo dolu" simgesi)
  → bitti: BOŞTA
SAVUNMA (dalga başladığında hemen)
  → sırtındaki eti bırakmaz, kapı önündeki toplanma noktasına gider
  → 8 m içindeki dalga ejderhasına saldırır
  → dalga bitti: BOŞTA
```

Savaşçı orman sınırını (`World.MaxZ`) geçmez. Derin Orman'a sadece Savaşçı Zırhı alınmışsa girer.

### 2.2 Erzak komisi

**Tek işi:** depodaki çiğ eti mangallara dağıtmak.

```text
BOŞTA (depo yanında)
  → depoda et yok: bekle
  → aç mangalları bul: çalışır durumda, girdi doluluk oranı < %60
  → yoksa bekle
  → en düşük doluluk oranlı mangalı seç (eşitlikte en yakın)
  → AL: depodan min(kapasite, depodaki et, mangalın boş yeri) kadar al
GÖTÜR
  → mangal girdisine yürü, aktar
  → mangal yandıysa: geri dön, eti depoya geri koyma, başka aç mangal seç
  → bitti: BOŞTA
```

Adana mangalı (3. ızgara) 2 et ister. Komi ona da aynı kurala göre et taşır. Doluluk oranı `girdi / girdi kapasitesi` ile hesaplanır, tarif farkı ayrıca hesaba girmez.

### 2.3 Aşçı

**Tek işi:** atandığı mangalın Pişir karesinde durup pişirmek. Her mangalın kendi aşçı açılımı vardır.

```text
GİT → kendi mangalının Pişir karesine
PİŞİR
  → girdi var VE çıkış tepsisinde yer var VE mangal yanmıyor: süre ilerler
  → girdi yok: "Et yok" simgesi, yerinde bekle
  → tepsi dolu: "Tepsi dolu" simgesi, yerinde bekle
  → mangal yanıyor: güvenli noktaya kaç, yangın sönünce GİT
```

| Değer | Taban | Yükseltme |
|---|---|---|
| Kebap süresi | 2.0 sn | **Izgara** ×(1 + 0.25·sv), 5 sv |
| Ejder Adana | 2 et, 3.5 sn | aynı Izgara yükseltmesi |
| Girdi kapasitesi | 14 | — |
| Çıkış tepsisi | 18 | — |

**Yardım bonusu.** Oyuncu aşçının yanında Pişir karesinde durursa o mangal ×1.5 hızlı pişirir. Oyuncu tek başınaysa ×1.0.

### 2.4 Servis komisi

**Tek işi:** pişmiş ürünü mangaldan tezgâha, ayranı fıçıdan tezgâha taşımak. Kasa işletmez.

```text
BOŞTA (mangallarla tezgâh arasında)
  → ihtiyaç puanı en yüksek tezgâh stoğunu bul:
        ihtiyaç = (stok kapasitesi − stok) + 6 × (bekleyen siparişte o üründen eksik var mı)
  → o ürünün en dolu kaynağını seç (mangal çıkışı ya da ayran fıçısı)
  → AL: min(kapasite, kaynak, tezgâhın boş yeri)
GÖTÜR → tezgâh stok halkasına aktar → BOŞTA
```

Arabalı servis açılınca **Servis Komisi 2** gelir ve sadece arabalı servis tepsisine taşır.

### 2.5 Kasiyer (satış görevlisi)

**Tek işi:** Kasa karesinde durup sırası gelen müşteriye satış yapmak. Hiç yürümez.

```text
SATIŞ (her 0.16 sn)
  → kuyruğun önünde müşteri yok: bekle
  → müşterinin siparişindeki bir sonraki ürün stokta yok: bekle ("Ürün yok" simgesi tezgâhta)
  → var: 1 ürünü stoktan müşteriye ver
  → sipariş tamamlandı: ödeme bir kez oluşur, müşteri ayrılır
```

Arabalı servisin kendi kasiyeri yoktur: **Servis Penceresi** açılışı bir kasiyerle gelir.

### 2.6 Oyuncu

- Zincirin her halkasını kendisi yapabilir. İşçi varken de yardım edebilir (Pişir karesinde ×1.5, Kasa karesinde kasiyerle birlikte satış ×2 hız).
- Sırtta tek tür ürün taşır. Çiğ et ve pişmiş kebap karışmaz. Kebap ve Adana birlikte taşınabilir, ayran ayrı.
- Bir alana girince aktarım 0.08 sn / ürün hızıyla otomatik başlar. Alandan çıkınca durur.

### 2.7 Zincir hızları (taban, dakikada ürün)

| Halka | Formül | Taban sonuç |
|---|---|---|
| Savaşçı (1 kişi) | kapasite / (av süresi + yürüyüş) | ≈ 12 et/dk |
| Erzak komisi | kapasite / (2 × mesafe / hız + aktarım) | ≈ 40 et/dk (iki mangala yeter) |
| Aşçı (1 mangal) | 60 / 2.0 | 30 kebap/dk |
| Servis komisi | kapasite / tur süresi | ≈ 35 ürün/dk |
| Kasiyer | 60 / 0.16 | 375/dk (asla darboğaz değil) |
| Müşteri talebi | 60 / 3.5 sn × 2.1 ürün | ≈ 36 ürün/dk |

Sonuç: tam kadroda **darboğaz et teminidir**. Savaşçı sayısı, Derin Orman ve Savaşçı Gücü bunu çözer. Sonra darboğaz talebe geçer; Ün yükseltmesi ve arabalı servis bunu açar. Tasarım bilerek böyle kuruldu.

---

## 3. Müşteriler

### 3.1 Müşteri türleri

| Tür | Oran | Sipariş | Sabır | Bahşiş tabanı |
|---|---|---|---|---|
| Köylü | %75 | 1–2 kebap; ayran açıksa %45 olasılıkla 1 ayran | 30 sn + 4 sn / ürün | 0–1 |
| Şövalye | %25 | 3–5 kebap; Adana stoğu siparişe yetiyorsa Adana | 40 sn + 4 sn / ürün | 2 |
| Araba (sadece servis penceresi) | her 11 sn, en fazla 3 | 3–6 kebap + ayran açıksa 1–3 ayran | 50 sn | 3–7 |

Müşteri gelme aralığı: `3.5 sn / (1 + 0.1 × Ün seviyesi)`, ±%30 rastgele. Kuyruk 6 kişiyle dolarsa yeni müşteri gelmez.

### 3.2 Sabır ve memnuniyet

Sabır sayacı müşteri kuyruğa girdiği anda başlar. Satış başladığında durur.

```text
kalan oran r = kalan sabır / toplam sabır

r > 0.6   😊 yeşil yüz
0.3–0.6   😐 sarı yüz
r < 0.3   😠 kırmızı yüz, baloncuk titrer
r = 0     müşteri kızgın ayrılır: ödeme yok, "😠" yükselir, satış kaçtı sayılır
```

Ödeme anında:

```text
taban tutar = Σ ürün fiyatı
bahşiş      = bahşiş tabanı + (r > 0.8 ise taban tutarın %20'si, "Çok hızlı!" yazısı)
seri çarpanı = 1 + 0.05 × mutlu seri (en fazla ×1.5)
ödeme       = (taban tutar + bahşiş) × seri çarpanı × 2x Kazanç çarpanı
```

- **Mutlu seri:** r ≥ 0.3 ile ödeyen her müşteri seriyi +1 artırır. Kızgın ayrılan müşteri seriyi 0'a indirir. HUD'da para sayacının yanında küçük "🔥 ×1.25" etiketi.
- **Ceza yok.** Kızgın müşteri sadece o satışı ve seriyi kaybettirir. Oyun kolay kalır.
- **Öğretici koruması.** İlk 3 dakika ve öğretici bitene kadar sabır bitmez (yüz sarıda kalır).

### 3.3 Arabalı servis

Arabalar şeritte sıraya girer. Öndeki araba 3.4 m'den yakınsa durur. Sabır bitince korna çalar, sipariş baloncuğu kızarır, araba ödemeden çıkar. Ödeme kendi para yığınına düşer.

---

## 4. Ejderhalar ve savaş matematiği

### 4.1 Ejderha tablosu

| Tür | Kademe | Can | Saldırı | Aralık | Hız | Algılama | Et | Nerede |
|---|---|---|---|---|---|---|---|---|
| Kertenkele | 0 | 3 | yok, 3 m'de kaçar | — | 2.4 | — | 2 | Orman, en fazla 6 |
| Yavru Ejder | 1 | 10 | Isırık 8 | 1.2 sn | 2.5 | 4.5 m | 3 | Orman en fazla 2, dalgalar |
| Kaya Ejder (Brute) | 2 | 36 | Isırık 16, 0.5 sn uyarılı | 1.6 sn | 2.1 | 5 m | 7 | Derin Orman, en fazla 3 |
| Ateş Ejder | 2 | 38 | Ateş 10 (koni, 4 m) | 2.5 sn | 2.0 | — | 4 | Sadece dalgalar |
| Ejder Kral (boss) | 3 | 160 | Isırık 22 + ateş 14 alan | 1.4 / 4 sn | 1.7 | — | 12 + sandık | Her 5. dalga |

- **Orman ejderhası** sadece algılama mesafesinde ve oyuncu surun dışındayken saldırır. Yuvasından 9 m uzaklaşırsa geri döner ve canı dolar.
- **Yeniden doğma:** ölen her orman ejderhası 6 sn sonra, oyuncudan en az 8 m uzakta, rastgele bir noktada yeniden doğar. Sayılar yukarıdaki üst sınırları aşmaz.
- **Uyarılı saldırı:** Kaya Ejder ısırmadan 0.5 sn önce eğilir ve altında kırmızı halka çıkar. Oyuncu kaçarsa ısırık boşa gider. Zorluk hissi verir ama haksız değildir.

### 4.2 Silah kademesi ve hasar formülü

Silahlar (Yükseltme Çadırı → Silah):

| Kademe | Silah | Taban hasar | Fiyat |
|---|---|---|---|
| 0 | Satır | 1 | başlangıç |
| 1 | Kılıç | 3 | 120 |
| 2 | Balta | 7 | 600 |
| 3 | Altın Kılıç | 16 | 2400 |

Ayrıca **Bileme** yükseltmesi: her seviye +%15 hasar, 5 seviye (fiyatlar §6.2). Silah kademesi değişince bileme seviyesi korunur.

```text
Δ = silah kademesi − ejderha kademesi
kademe çarpanı:
   Δ < 0  → orman ejderhası: 0 (vuruş geçmez, kıvılcım + "{silah} gerekli!")
            dalga ejderhası: 0.5 (savunmada herkes katkı verebilsin)
   Δ = 0  → 1.0
   Δ ≥ 1  → 2.5   (karar 11.12.2026: bir alt kademe her zaman tek vuruşta ölür)

hasar = taban hasar × kademe çarpanı × (1 + 0.15 × bileme) × (kritikse 2)
kritik olasılığı %15. Saldırı aralığı 0.38 sn, menzil 2.1 m.
```

Bileme 0'da **öldürmek için gereken vuruş** (oyuncunun hissedeceği fark):

| | Kertenkele (3) | Yavru (10) | Kaya Ejder (36) | Ateş Ejder (38, dalga) | Ejder Kral (160, dalga) |
|---|---|---|---|---|---|
| Satır | 3 | 20 (sadece dalga) | geçmez | 76 | 320 |
| Kılıç | **1** | 4 | geçmez | 26 | 107 |
| Balta | 1 | **1** | 6 | 6 | 46 |
| Altın Kılıç | 1 | 1 | **1** | **1** | 10 |

Her yeni silahla bir önceki kademenin ejderhası tek vuruşta ölür (Altın Kılıç: 16 × 2.5 = 40 ≥ 38 ve 36). Ateş Ejder canı 40 yerine 38: tam eşitlikte kayan nokta hatası tek vuruşu bozmasın. Hasar karşılaştırması `hasar >= can - 0.001` ile yapılır. Boss'u tek başına kesmek için Altın Kılıç gerekir. Daha zayıf silahla kuleler ve savaşçılar boss'u yine indirir, oyun takılmaz.

### 4.3 Oyuncu canı

| Değer | Sayı |
|---|---|
| Taban can | 100, **Can** yükseltmesi +40 / sv, 5 sv (en fazla 300) |
| Köyde dolum | 30 / sn (surun içi) |
| Dışarıda dolum | 4 / sn, son hasardan 2.5 sn sonra başlar |
| Bayılma | Sırttaki çiğ et yere düşer ve 60 sn yerde kalır, para kaybolmaz. 2.6 sn sonra köyde tam canla uyanır. |

Hedef denge: aynı kademedeki **tek** ejderhayla dövüşte oyuncu hiç bayılmaz. Üç ejderhaya aynı anda girerse can yükseltmesi olmadan bayılabilir. Kontrol: Kılıçla Yavru 4 vuruş = 1.5 sn, bu sürede 1–2 ısırık = 16 hasar. Baltayla Kaya Ejder 6 vuruş = 2.3 sn, 1–2 ısırık = 32 hasar. Üç Kaya Ejder aynı anda dakikada 100+ hasar verir; Derin Orman için Can sv 2 önerilir ve açılış paneli bunu yazar.

### 4.4 Vuruş hissi (mevcut, korunacak)

Beyaz yanıp sönme, hasar sayısı, kritikte büyük sarı sayı, hit-stop (küçük 0.06 sn, büyük 0.12 sn, boss 0.35 sn), ekran sarsıntısı, ölümde parçacık + "×N kombo" (2.5 sn içinde art arda öldürme). Kule ve savaşçı vuruşlarında yanıp sönme yok, sadece hafif itme.

### 4.5 Dalgalar ve savunma

- Dalgalar **Sur ve Kapı** alındıktan 90 sn sonra başlar. Sonra her 180 sn'de bir dalga gelir (1. dalga ≈ 8:30, 5. boss dalgası ≈ 20:30, 9. dalga ≈ 32:30). 9. dalgadan sonra gelen dalgalar 9. dalganın bütçesini tekrarlar. Dalgadan 15 sn önce HUD uyarısı ve giriş yönünü gösteren ok çıkar.
- Dalga bütçesi: `puan = 3 + round(1.5 × dalga no)`. Maliyet: Yavru 1, Ateş Ejder 3, Ejder Kral 10. Her 5. dalga boss dalgasıdır (bütçenin 10'u boss'a gider).
- Birden çok giriş açıksa bütçe girişlere paylaştırılır. Toplam puan değişmez (Codex planı §3).
- **Kapı** canı 60 (Sur sv 2: 120). Kapı düşünce ejderhalar en yakın üretim yapısına gider.
- **Yanma:** ejderhanın vurduğu mangal, tezgâh ya da fıçı 12 sn yanar ve o sürede çalışmaz. Oyuncu yanında durursa söndürme 2 kat hızlıdır. Stoklar korunur.
- **Kule:** menzil 9.5 m, 0.9 sn'de bir ok, hasar `2 + Kule sv`.
- Dalga, sahadaki tüm dalga ejderhaları ölünce biter: "Dalga püskürtüldü!" ve dalga başına ödül `20 + 10 × dalga no` para (kapı önüne yığın olarak düşer).
- **Bölge sonu:** 10. dalga Orman Köyü'nün final dalgasıdır ve kendiliğinden gelmez. Açılış tablosundaki #20 alınınca kapı önünde **"Ejder Kral'ı çağır"** alanı çıkar; oyuncu hazır olduğunda basar. Final dalgası kazanılınca ve Codex planı §4'teki diğer koşullar tamamsa bölge tamamlanır. Böylece final, oyuncu hazır olmadan gelmez.

---

## 5. İlerleme ve açılış sırası (Orman Köyü)

### 5.1 Açılış kuralları

- Haritada aynı anda **en fazla 2 açılış alanı** görünür: sıradaki zorunlu açılış ve bir yan açılış.
- Bir açılış alanına para kısmen ödenebilir. Ödenen kısım kayıtta kalır.
- **Görev çubuğu** (HUD üstü): sıradaki zorunlu açılışı yazar ("Kasiyer'i aç · 40/60"). Ok o alanı gösterir. Görev tamamlanınca `fiyatın %15'i` kadar ödül parası düşer.
- Ön koşullu açılışlar ön koşul tamamlanmadan görünmez. Örnek: Derin Orman alanı Balta alınmadan görünmez.

### 5.2 Sıra, fiyat ve hedef zaman

Hedef zamanlar şu varsayımla hesaplandı: ilk 3 dakikada gelirin tamamı açılışlara gider, 3–17. dakikalarda yaklaşık %75'i, sonrasında %65'i; kalanı panolara harcanır. Dakikalık gelir (DG), o açılıştan sonra beklenen gelirdir.

| # | Açılış | Fiyat | Ön koşul | Hedef zaman | Sonraki DG | Neden bu sırada |
|---|---|---|---|---|---|---|
| 1 | Izgara 2 | 30 | — | 0:40 | 45 | İlk hızlı ödül, döngüyü öğretir |
| 2 | Kasiyer (tezgâh 1) | 60 | 1 | 2:00 | 70 | Oyuncuyu kasadan kurtarır |
| 3 | Yükseltme Çadırı | 40 | 2 | 2:45 | — | Kılıç, çanta, hız |
| 4 | Aşçı 1 (ızgara 1) | 100 | 2 | 4:15 | 110 | Pişirme otomatikleşir |
| 5 | Okçu Kulesi 1 | 80 | 4 | 5:15 | — | Dalgadan önce savunma |
| 6 | Sur ve Kapı | 150 | 5 | 7:00 | — | 90 sn sonra 1. dalga |
| 7 | Servis Komisi 1 | 180 | 4 | 9:00 | 150 | Taşıma otomatikleşir |
| 8 | Ayran Fıçısı | 200 | 7 | 11:00 | 180 | Sipariş değeri artar |
| 9 | Kışla + Savaşçı 1 + Et Deposu | 300 | 6 | 13:30 | 210 | Av otomatikleşir |
| 10 | Aşçı 2 (ızgara 2) | 250 | 9 | 15:15 | 240 | |
| 11 | Erzak Komisi 1 | 350 | 9 | 17:15 | 280 | **Tam otomatik zincir** |
| 12 | Okçu Kulesi 2 | 300 | 6 | 18:45 | — | 5. dalga (boss, ≈ 20:30) öncesi |
| 13 | Izgara 3 (Ejder Adana) | 450 | 11 | 21:00 | 330 | Yeni ürün, şövalyeler Adana ister |
| 14 | Aşçı 3 (ızgara 3) | 350 | 13 | 22:30 | 360 | |
| 15 | Savaşçı 2 | 400 | 9 | 24:00 | 390 | Et darboğazını açar |
| 16 | Servis Penceresi + Servis Komisi 2 | 600 | 14 | 26:15 | 450 | Arabalar gelir |
| 17 | Derin Orman | 800 | Balta | 28:45 | 520 | Kaya Ejder 7 et düşürür |
| 18 | Savaşçı 3 | 700 | 15 | 30:45 | 560 | |
| 19 | Erzak Komisi 2 | 600 | 16 | 32:30 | 600 | |
| 20 | Sur sv 2 + Okçu Kulesi 3 | 1000 | 12 | 35:00 | — | "Ejder Kral'ı çağır" alanını açar |
| 21 | **10. dalga: Ejder Kral** (oyuncu çağırır) | — | 20 | 36–45:00 | — | Bölge tamamlanır |

Bütün bölge **45–60 dakika** sürer. Mevcut `Game.cs` açılış listesi bu tabloya göre yeniden sıralanır. Eski kayıtlardaki açılışlar korunur (Codex planı §2 kayıt geçişi).

### 5.3 Ekonomi denetim formülü

Her açılış için:

```text
bekleme süresi ≈ fiyat / (DG × pay)       (pay: ilk 3 dk 1.0, 3–17 dk 0.75, sonra 0.65)
hedef: ilk 10 dk'da ≤ 90 sn, sonrasında ≤ 180 sn
```

Kontrol hesabı: 17:15'e kadar beklenen toplam gelir ≈ 2.350, açılışlara giden ≈ 1.740 (%74). 17:15–35:00 arası gelir ≈ 8.000, açılışlar ≈ 5.200 (%65). Tablo kendi içinde tutarlı.

AutoPilot testinde (§10) gerçek açılış zamanları bu tablodan %40'tan fazla saparsa fiyat ya da üretim hızı ayarlanır.

---

## 6. Yükseltmeler

### 6.1 Yükseltme Çadırı (oyuncu)

| Yükseltme | Seviyeler ve fiyat | Etki |
|---|---|---|
| Silah | 120 · 600 · 2400 | Kademe 1–3 (§4.2) |
| Bileme | 60 · 140 · 320 · 700 · 1500 | +%15 hasar / sv |
| Çanta | 40 · 90 · 180 · 350 · 700 | Kapasite 6 + 2·sv (en fazla 16) |
| Hız | 60 · 150 · 350 · 800 | +%10 yürüme / sv |
| Can | 50 · 120 · 280 · 600 · 1200 | +40 can / sv |

### 6.2 İşletme Panosu (tezgâh yanında, Kasiyer açılınca)

| Yükseltme | Seviyeler ve fiyat | Etki | Görünme koşulu |
|---|---|---|---|
| Izgara | 80 · 200 · 450 · 900 · 1800 | Pişirme hızı ×(1 + 0.25·sv) | Aşçı 1 |
| Lezzet | 150 · 400 · 900 · 2000 · 4000 | Kebap fiyatı 5 + sv; Adana 14 + 2·sv | Aşçı 1 |
| Ün | 200 · 500 · 1200 · 2500 | Müşteri sıklığı +%10 / sv | Servis Komisi 1 |
| Ayran | 100 · 260 · 600 · 1300 | Fıçı hızı ×(1 + 0.3·sv) | Ayran |
| Personel Hızı | 120 · 300 · 700 · 1500 · 3000 | Tüm işçiler +%10 hız | Servis Komisi 1 |
| Personel Çantası | 150 · 400 · 900 · 2000 | Tüm taşıyıcılar +1 kapasite | Servis Komisi 1 |
| Et Deposu | 200 · 500 · 1200 | Depo +20 | Kışla |

### 6.3 Kışla Panosu (kışla yanında)

| Yükseltme | Seviyeler ve fiyat | Etki |
|---|---|---|
| Savaşçı Gücü | 200 · 500 · 1200 · 2500 | Savaşçı hasarı +1 / sv |
| Savaşçı Zırhı | 900 | Savaşçılar Derin Orman'da kademe 2 avlar |
| Kule | 120 · 300 · 700 · 1500 · 3000 | Kule hasarı 2 + sv |
| Sur | 1000 (açılış tablosu #20) | Kapı canı 120 |

Panolar mevcut Yükseltme Çadırı panelinin aynısıdır: oyuncu alana basınca alttan açılır, çıkınca kapanır. Üç panoya bölmek listeyi kısa tutar ve oyuncuyu ilgili yapıya yürütür.

**Kırmızı "!" işareti:** bir panoda parası yeten yükseltme varsa panonun üstünde çıkar.

---

## 7. Çarpışma ve yol bulma

Şu an karakterler her nesnenin içinden geçiyor. Bu kaldırılacak.

**Seçim:** Unity **AI Navigation** paketi (`com.unity.ai.navigation`). Dünya koddan kurulduğu için NavMesh, `Game.Boot` dünyayı kurduktan sonra çalışma anında `NavMeshSurface.BuildNavMesh()` ile oluşturulur. Açılışla yeni yapı eklenince ya da Derin Orman açılınca yeniden oluşturulur (birkaç ms, yükleme anında).

| Nesne | Kural |
|---|---|
| Binalar, mangallar, tezgâhlar, fıçı, çadır, kule, sur, ağaç gövdeleri, kayalar, çeşme, araba yolu kenarı | Engel. Kutu ya da kapsül sınır. NavMesh'te delik açar. |
| Açılış alanları, iş kareleri (Pişir, Kasa), stok halkaları | Yürünebilir. Engel değil. |
| Kapı | Açıkken yürünebilir. Dalgada kapı kapanır, kırılınca yine açılır. |
| Oyuncu | Joystick yönünde `NavMeshAgent.Move` ile hareket eder. Engele sürtünerek kayar, içinden geçmez. |
| İşçiler ve müşteriler | `NavMeshAgent`. Birbirleriyle **yumuşak ayrışma**: birbirlerini hafifçe iterler ama sert çarpışma yok, böylece kalabalıkta tıkanma olmaz. |
| Uçan ejderhalar | NavMesh kullanmaz, binaların üstünden uçar. Yerdeki ejderhalar NavMesh kullanır. |
| Arabalar | Kendi şeritlerinde sabit rota, NavMesh dışı. |

Kabul: oyuncu hiçbir binanın içine giremez, işçiler binaların etrafından dolanır, öğretici rotası ve AutoPilot eskisi kadar satış yapar (en fazla %10 düşüş).

---

## 8. Menüler ve ekranlar

| Ekran | İçerik | Açılış |
|---|---|---|
| **HUD** | Sol üst para (+ mutlu seri etiketi), üst orta görev çubuğu ve dalga sayacı, sağ üst menü düğmesi; sol kenar 2x Kazanç ve geçici güçlendirmeler, sağ kenar teklif simgeleri; alt yarı dokununca çıkan joystick | Hep |
| **Yapı üstü simgeler** | "Et yok", "Tepsi dolu", "Ürün yok", "Depo dolu", "Yanıyor", işçi uyku "z" | Duruma göre |
| **Pano paneli** | Yükseltme satırları: simge, ad, seviye, etki, satın al / reklam izle | Alana basınca |
| **Açılış alanı** | Ad, fiyat, ödenen kısım dolum çubuğu; eksik %40'tan azsa "Reklamla tamamla" küçük düğmesi | Hep |
| **Dalga uyarısı** | 15 sn kala şerit + giriş oku; dalga bitince "Dalga püskürtüldü! +ödül" | Dalga |
| **Hoş geldin geri** | Çevrimdışı kazanç, "Al" ve "2 katını al (video)" | Oyun açılınca, kazanç > 0 ise |
| **Ayarlar** | Ses, müzik, titreşim, dil (TR/EN), gizlilik seçenekleri (gerekiyorsa), satın alımları geri yükle (IAP gelince), ilerlemeyi sıfırla (iki adımlı onay) | Menü düğmesi |
| **Bölge haritası** | Codex planı §4 | Bölge tamamlanınca ve menüden |
| **Bölge tamamlandı** | Kutlama, istatistik (süre, satılan kebap, avlanan ejderha), ödül, "Haritaya git" | 10. dalga sonrası |

Bütün metinler `Core/Loc.cs` tablosunda TR+EN birlikte.

---

## 9. Ödüllü reklamlar

Sadece **ödüllü video** kullanılır. Oyun arası zorunlu reklam (interstitial) bu sürümde **yok**. Gelir verisi gelince ayrıca karar verilir.

Genel kurallar:
- İlk 3 dakikada ve öğretici bitene kadar hiçbir reklam teklifi görünmez (2x Kazanç dahil).
- Ekranda aynı anda en fazla bir geçici teklif simgesi olur. 2x Kazanç düğmesi bunun dışındadır.
- Günlük toplam en fazla 30 ödüllü video. Sınıra gelince teklifler gizlenir.
- Reklam hazır değilse teklif görünmez. Reklam izlenmeden kapanırsa ödül verilmez, bekleme süresi başlamaz.

| # | Yer | Ne zaman görünür | Ödül | Bekleme |
|---|---|---|---|---|
| 1 | **2x Kazanç** (sol kenar, var) | Hep (ilk 3 dk sonrası) | 3 dk tüm gelir ×2; üst üste en fazla 10 dk'ya kadar uzar | Yok |
| 2 | **Eksiği tamamla** (açılış alanı) | Oyuncu alandayken parası yetmiyor ve eksik ≤ fiyatın %40'ı | Eksik kısım ödenir, alan açılır | Aynı alan için 1 kez, genel 3 dk |
| 3 | **Bedava yükseltme** (pano, var) | Satır parası yetmiyor | O seviye bedava | 2 dk |
| 4 | **Büyük Çanta** (sağ kenar teklif) | Oyuncu sırtı dolu halde bir alana 3 kez geldiyse | 3 dk taşıma kapasitesi ×2 | 5 dk |
| 5 | **Hızlı Mangal** (sağ kenar teklif) | Bir mangal girdisi 10+ et ile bekliyorsa | 2 dk bütün mangallar ×2 hız | 5 dk |
| 6 | **Ejder Avcıları** (dalga uyarısında) | Dalga başlamadan 15 sn önce | Dalga boyunca 3 geçici altın zırhlı savaşçı | Her dalga |
| 7 | **Yerinde kalk** (bayılınca) | Oyuncu bayıldığında, 3 sn'lik geri sayım | Bulunduğu yerde tam canla kalkar, eti düşmez | 3 dk |
| 8 | **Çevrimdışı ×2** (hoş geldin) | Çevrimdışı kazanç ≥ 50 | Kazanç ×2 | Açılış başına 1 |
| 9 | **Ejder Yumurtası** (haritada uçan sandık) | Her 4 dk'da bir, 30 sn kalır | Dokununca 1 dk'lık gelir; video izlerse 3 dk'lık gelir | 4 dk |
| 10 | **Bölge ödülü ×2** | Bölge tamamlandı ekranı | Bölge ödülü ×2 | 1 kez |

Ödül miktarları her zaman "dakikalık gelir" üzerinden hesaplanır. Böylece oyunun her aşamasında anlamlı ama ekonomiyi bozmayan bir miktar olur. Dakikalık gelir, son 3 dakikada kazanılan paranın ortalamasıdır; en az 30.

Gerçek AdMob kimlikleri Tarık'ın onayı gelince Claude tarafından girilir. Codex reklam kodunu (`Core/AdService.cs`, `Core/MonetizationConfig.cs`) değiştirmez; yeni yerleşimler için sadece `AdService.ShowRewarded(Action<bool>)` çağrılır.

**Sonra (bu sürümde yok):** "Reklamsız Paket" uygulama içi satın alımı (ödülü video izlemeden verir) ve isteğe bağlı oyun arası reklam.

---

## 10. Test ve denge ölçütleri

AutoPilot (`Dev/AutoPilot.cs`) yeni zinciri oynayabilecek şekilde güncellenir: önce görev çubuğundaki açılışa para biriktirir, artan parayla panodaki en ucuz yükseltmeyi alır.

| Ölçüt | Hedef | Nasıl ölçülür |
|---|---|---|
| İlk açılış | ≤ 60 oyun sn | `--fresh --autoplay --timescale 4` günlüğü |
| Kasiyer | ≤ 150 oyun sn | aynı |
| Tam otomatik zincir (#11) | ≤ 20 oyun dk | aynı |
| Bölge tamamlanması | 40–65 oyun dk (AutoPilot final alanı çıkınca çağırır) | aynı |
| Kızgın ayrılan müşteri | tam kadroda < %5 | sayaç |
| Ürün korunumu | eşitlik her saniye doğru | EditMode + oyun içi kontrol |
| Bayılma | AutoPilot oturumu başına ≤ 3 | sayaç |
| Çarpışma | oyuncu hiçbir engelin içinde değil | oyun içi kontrol |

EditMode testleri: hasar formülü (§4.2 vuruş tablosu birebir), sabır ve ödeme formülü, açılış sırası ve ön koşullar, reklam bekleme ve günlük sınır, ürün korunumu, eski kayıt geçişi.

---

## 11. Uygulama sırası (Codex)

Codex planındaki adımlar korunur, araya bu belgenin kalan işleri eklenir. Her adım ayrı commit, testler yeşil, ilgili `tools/play.sh` çekimi ve defter güncellemesi.

| Adım | Kapsam | Belge bölümü |
|---|---|---|
| 1 | Manuel mangal ve kasa | **Bitti** (`f863e5e`) |
| 2 | Çarpışma ve NavMesh | Bitti · `f04008f` |
| 3 | Mutfak ve tezgâh kadrosu: aşçı (mangal başına), kasiyer, servis komisi | Bitti · `15fcaeb` |
| 4 | Et deposu, savaşçı teslimi, erzak komisi | Bitti · `449d99d` |
| 5 | Müşteri sabrı, memnuniyet, bahşiş, mutlu seri, Ün | Uygulandı. Çok kalemli sipariş ve VIP `bc118a8`. |
| 6 | Hasar formülü, bileme, ejderha tablosu, uyarılı saldırı, yeniden doğma | Uygulandı. Kral dövüşü `bf7da4c`, son av dengesi `ecb7415`. |
| 7 | Açılış sırası ve fiyatlar, görev çubuğu, üç pano | Uygulandı. Görev `e2ca61a`, son personel fiyatları `c189f82`. |
| 8 | Yapı üstü simgeler, menüler, hoş geldin ekranı | Uygulandı. Çevrimdışı kart `81459eb`, günlük ödüller `c309665`. |
| 9 | Ödüllü reklam yerleşimleri (#2, #4–#10) | 1.0.0'da 2× gelir, yükseltme, çevrimdışı ödülü 2× ve elmas videosu aktif. Açılış eksiği, geçici çanta/mangal/savaşçı, diriltme, yumurta ve bölge ödülü videosu tasarımda. |
| 10 | Hasar ve arazi genişlemesi, şehir bitişi, bölge haritası | Uygulandı. Kral zaferi ve gerçek seyahat `9dc39ba`, yeni bölgeler duyurusu `7f44d4e`. |
| 11 | Denge turu: AutoPilot ölçütleri, sonuç tablosu deftere | Son 5 dk Orman/Çöl ölçümleri [plan §7–8](PROFESYONEL_OYUN_PLANI.md#7-son-testflight-geri-bildirimi--uygulama-sırası). 10 dk cihaz ve son bölge denge turu açık. |

Çarpışma (adım 2) bilerek işçilerden önce: yeni işçilerin hepsi yol bulmaya dayanıyor.

---

## 12. Tarık'ın kararı gereken konular

Varsayılan değerler yukarıda yazılı. Tarık başka bir şey demedikçe bunlar uygulanır.

| Konu | Varsayılan |
|---|---|
| Oyun arası zorunlu reklam | Yok |
| Kızgın müşteri cezası | Sadece satış ve seri kaybı |
| Para toplama | Elle (otomatik toplama yükseltmesi yok) |
| Bölge süresi | 45–60 dk |
| Premium para (elmas vb.) | Yok |
