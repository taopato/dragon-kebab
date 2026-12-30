# Ejderha Kebapçısı (Dragon Kebab Tycoon)

Ejderha avlayıp kebap yaptığınız, bir yandan da köyünüzü saldırılardan koruduğunuz mobil oyun. İşletme oyunu ile hafif kule savunmasını birleştiriyor. Unity ile geliştirdim.

| Köy | Saldırı | Buz Geçidi | Çöl | Harita |
| --- | --- | --- | --- | --- |
| ![Köy](store/ios-tr/01-village.jpg) | ![Ejderha saldırısı](store/ios-tr/02-raid.jpg) | ![Buz Geçidi](store/ios-tr/05-ice.jpg) | ![Çöl](store/ios-tr/06-desert.jpg) | ![Bölge haritası](store/ios-tr/04-map.jpg) |

## Oyun döngüsü

```mermaid
flowchart LR
    Av["Ejderha avla"] --> Et["Eti köye taşı"]
    Et --> Izgara["Izgarada pişir"]
    Izgara --> Satis["Müşteriye sat"]
    Satis --> Altin["Altın kazan"]
    Altin --> Ekip["Aşçı, kasiyer, komi, savaşçı al"]
    Ekip --> Av
    Altin --> Savunma["Kapı ve kule"]
    Savunma --> Dalga["Ejderha dalgası"]
    Dalga --> Kral["Ejder Kral · sonraki bölge"]
```

Başta her işi oyuncu yapıyor. Para kazandıkça işler tek tek çalışanlara geçiyor ve oyuncu ava, savunmaya, büyümeye vakit ayırabiliyor.

Beş bölgenin her birinde farklı bir kural var: Orman Köyü temel döngüyü öğretiyor, Buz Geçidi'nde ateşin sönmemesi gerekiyor, Ateş Vadisi'nde ızgaralar alev alıyor, çölde kervanlar toplu sipariş veriyor, Ejder Dağı'nda ise ağır silahla savunma yapılıyor.

## Mimari

```mermaid
flowchart TB
    Game["Game · kurulum ve oyun durumu"] --> Core["Core · Balance, Economy, SaveData, Regions"]
    Game --> World["World · ızgara, tezgâh, bölge kuralları, dalgalar"]
    Game --> Actors["Actors · oyuncu, çalışanlar, müşteriler, ejderhalar"]
    Game --> UI["UI · HUD, harita, görev, yükseltme"]
    Actors --> Nav["VillageNavigation · NavMesh"]
    World --> Core
    Actors --> Core
    Testler["EditMode testleri"] --> Core
    Dev["Dev · AutoPilot, komut satırı bayrakları"] --> Game
```

- **Sahne koddan kuruluyor.** `Main.unity` boş. `Game` açılışta köyü, bölgeye özel kuralları ve arayüzü oluşturuyor. Yeni bölge eklemek için sahne kopyalamak gerekmiyor.
- **Bütün sayılar tek yerde.** Fiyat, can, hız ve süreler [`Balance.cs`](game/Assets/_Game/Scripts/Core/Balance.cs) içinde.
- **Tek taşıma sistemi.** Oyuncu ve çalışanlar aynı `Interactor` ile malzeme alıp bırakıyor. İç içe geçen alanlarda yalnız en ortasında durulan alan çalışıyor.
- **Her köyün kendi kaydı var.** Altın, dalga ve açılan binalar bölgeye göre saklanıyor. Kayıt yarıda kesilirse oyun bir önceki sağlam kayda dönüyor.
- **Oyun kendini oynayabiliyor.** `AutoPilot` avlanıp pişirip satış yapıyor. Uzun denemeler ve ekran görüntüleri böyle alınıyor.

## Kullanılanlar

| Alan | Teknoloji |
| --- | --- |
| Oyun | Unity 6000.6.5f1, C#, URP, AI Navigation, Input System |
| Reklam | Google Mobile Ads, yalnız isteğe bağlı ödüllü reklam |
| Test | Unity Test Framework, otomatik oynayan geliştirme derlemesi |
| Yayın | GitHub Actions ile iOS imzalama ve TestFlight, Android App Bundle |

## Çalıştırma

`game/` klasörünü Unity 6000.6.5f1 ile açın. İlk kurulumda modelleri ve proje ayarlarını hazırlayın:

```powershell
powershell -File tools/Get-KenneyAssets.ps1
Unity.exe -batchmode -quit -projectPath game -executeMethod DragonKebab.EditorTools.ProjectSetup.Run
```

Sonra `Assets/_Game/Scenes/Main.unity` sahnesinde Play'e basın.

Geliştirme derlemesi komut satırından bölge, para ve zaman hızı alıyor. `tools/play.sh` Windows derlemesini üretip bu bayraklarla çalıştırır:

```bash
tools/play.sh deneme -- --fresh --autoplay --timescale 3 --quit-after 61
```

## Varlıklar

Modellerin ve seslerin çoğu [Kenney](https://kenney.nl) ve [Quaternius](https://quaternius.com) paketlerinden (CC0). Yazı tipleri Titan One ve Inter, SIL Open Font License ile kullanılıyor. Diğer varlıkların kaynağı bulundukları klasördeki lisans dosyasında.
