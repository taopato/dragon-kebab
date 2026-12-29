using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace DragonKebab
{
    // New saves start in English. The settings menu can switch the saved game language.
    public static class Loc
    {
        public static bool English;
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
        public static CultureInfo Culture => English ? En : Tr;

        public static void Init(string saved)
        {
            if (saved == "tr") English = false;
            else if (saved == "en") English = true;
            else English = true;
        }

        public static string T(string key)
        {
            if (Game.I != null && Game.I.Save != null && (key == "u.ayran" || key == "u.grill3" || key == "market.sign"))
            {
                string regionalKey = key + "." + Regions.Playing.Id;
                if (Table.TryGetValue(regionalKey, out var regional)) return English ? regional.en : regional.tr;
            }
            if (Game.I != null && Game.I.Save != null && key.Length == 2 && key[0] == 'w' && key[1] >= '0' && key[1] <= '3'
                && Table.TryGetValue("weapon." + Regions.Playing.Id, out var family))
                return string.Format(Culture, English ? family.en : family.tr, key[1] - '0' + 1);
            if (!Table.TryGetValue(key, out var pair)) return key;
            return English ? pair.en : pair.tr;
        }

        public static string F(string key, params object[] args) => string.Format(Culture, T(key), args);

        public static string Countdown(int seconds) => string.Format(Culture, "{0}:{1:00}", seconds / 60, seconds % 60);

        // Keys whose Turkish and English texts are empty or disagree on {n} placeholders.
        public static List<string> Problems()
        {
            var bad = new List<string>();
            foreach (var kv in Table)
            {
                if (string.IsNullOrEmpty(kv.Value.tr) || string.IsNullOrEmpty(kv.Value.en)) { bad.Add(kv.Key); continue; }
                for (int i = 0; i < 4; i++)
                    if (kv.Value.tr.Contains("{" + i + "}") != kv.Value.en.Contains("{" + i + "}")) { bad.Add(kv.Key); break; }
            }
            return bad;
        }

        private static readonly Dictionary<string, (string tr, string en)> Table = new Dictionary<string, (string, string)>
        {
            // Unlocks and areas
            { "u.grill2", ("2. Izgara", "Grill #2") },
            { "u.grill3", ("Taş Fırın Lahmacunu", "Stone Oven Flatbread") },
            { "u.tower1", ("Okçu Kulesi", "Archer Tower") },
            { "u.tower2", ("2. Okçu Kulesi", "Archer Tower #2") },
            { "u.cashier", ("Kasiyer", "Cashier") },
            { "u.wall", ("Sur ve Kapı", "Wall & Gate") },
            { "u.cook", ("Servis Komisi", "Service Porter") },
            { "u.chef1", ("1. Izgara Aşçısı", "Grill #1 Chef") },
            { "u.chef2", ("2. Izgara Aşçısı", "Grill #2 Chef") },
            { "u.chef3", ("Özel Menü Aşçısı", "Specialty Chef") },
            { "u.barracks", ("Kışla ve Et Deposu", "Barracks & Meat Depot") },
            { "u.supply", ("Erzak Komisi", "Supply Porter") },
            { "u.supply2", ("2. Erzak Komisi", "Supply Porter #2") },
            { "depot.sign", ("Et Deposu", "Meat Depot") },
            { "u.soldier", ("Savaşçı +1", "Warrior +1") },
            { "u.smith", ("Demirci Çadırı", "Upgrade Tent") },
            { "u.ayran", ("Ayran Fıçısı", "Ayran Barrel") },
            { "u.ayran.ice", ("Meyve Çayı", "Berry Tea") },
            { "u.ayran.fire", ("Kor Şerbeti", "Ember Sherbet") },
            { "u.ayran.desert", ("Naneli Ayran", "Mint Ayran") },
            { "u.ayran.peak", ("Dağ Balı Çayı", "Mountain Honey Tea") },
            { "dough.sign", ("Hamur Tezgâhı", "Dough Bench") },
            { "u.grill3.ice", ("Buzlu Şiş", "Frost Skewers") },
            { "u.grill3.fire", ("Ateşli Dürüm", "Ember Wrap") },
            { "u.grill3.desert", ("Çöl Lahmacunu", "Caravan Flatbread") },
            { "u.grill3.peak", ("Kralın Tabağı", "King's Platter") },
            { "market.sign.ice", ("Geçit Lokantası", "Frost Pass Kitchen") },
            { "market.sign.fire", ("Kor Lokantası", "Ember Kitchen") },
            { "market.sign.desert", ("Kervan Sofrası", "Caravan Kitchen") },
            { "market.sign.peak", ("Zirve Sofrası", "Summit Kitchen") },
            { "weapon.ice", ("Buz Mızrağı {0}", "Frost Pike {0}") },
            { "weapon.fire", ("Kor Palası {0}", "Ember Cleaver {0}") },
            { "weapon.desert", ("Kum Orağı {0}", "Dune Sickle {0}") },
            { "weapon.peak", ("Zirve Çekici {0}", "Summit Hammer {0}") },
            { "u.drive", ("Arabalı Servis", "Drive-Thru") },
            { "u.deep", ("Derin Orman", "Deep Forest") },
            { "u.east", ("Doğu Avlağı", "East Hunting Ground") },
            { "u.west", ("Batı Avlağı", "West Hunting Ground") },
            { "u.cook2", ("Tezgâh Komisi +1", "Market Porter +1") },
            { "unlocked", ("{0} açıldı!", "{0} unlocked!") },
            { "market.sign", ("Dragon Kebab", "Dragon Kebab") },

            // HUD
            { "offline.earned", ("Çevrimdışı kazanç +{0}", "Offline earnings +{0}") },
            { "village.safe", ("Güvende", "Safe") },
            { "wave.attack", ("Saldırı!", "Attack!") },
            { "wave.next", ("Dalga {0}  {1}", "Wave {0}  {1}") },
            { "wave.coming", ("Ejderhalar geliyor!", "Dragons incoming!") },
            { "wave.boss", ("EJDER KRAL GELİYOR!", "THE DRAGON KING IS COMING!") },
            { "wave.won", ("Dalga püskürtüldü!", "Wave repelled!") },
            { "raid.Swarm", ("Hızlı sürü", "Swift swarm") },
            { "raid.Armored", ("Zırhlı birlik", "Armored pack") },
            { "raid.Flying", ("Uçan birlik", "Flying pack") },
            { "raid.preview", ("{0} · {1} ejderha · {2} sn", "{0} · {1} dragons · {2}s") },
            { "raid.preview.one", ("{0} · {1} ejderha · {2} sn", "{0} · {1} dragon · {2}s") },
            { "raid.boss", ("Ejder Muhafızı", "Dragon Sentinel") },
            { "king.title", ("Ejder Kral", "Dragon King") },
            { "king.call", ("Kral yavrularını çağırıyor!", "The King calls his brood!") },
            { "raid.chest", ("Dalga ganimeti", "Raid loot") },
            { "raid.loot", ("Ganimet +{0} altın", "Loot +{0} coins") },
            { "raid.loot.gems", ("Ganimet +{0} altın ve +{1} elmas", "Loot +{0} coins and +{1} diamonds") },
            { "gate.broken", ("Kapı kırıldı!", "The gate is broken!") },
            { "menu.sound.on", ("Ses: Açık", "Sound: On") },
            { "menu.sound.off", ("Ses: Kapalı", "Sound: Off") },
            { "menu.lang", ("Dil: Türkçe", "Language: English") },
            { "menu.haptics.on", ("Titreşim: Açık", "Vibration: On") },
            { "menu.haptics.off", ("Titreşim: Kapalı", "Vibration: Off") },
            { "menu.reset", ("İlerlemeyi sıfırla", "Reset progress") },
            { "menu.reset.sure", ("Emin misin? Tekrar dokun", "Sure? Tap again") },
            { "daily.title", ("Günlük Ödüller", "Daily Rewards") },
            { "daily.day", ("Gün {0}", "Day {0}") },
            { "daily.take", ("Ödülü al", "Claim reward") },
            { "daily.tomorrow", ("Yarın tekrar gel", "Come back tomorrow") },
            { "daily.coins", ("+{0} altın", "+{0} coins") },
            { "daily.gems", ("+{0} elmas", "+{0} diamonds") },
            { "offline.title", ("Tekrar hoş geldin", "Welcome back") },
            { "offline.amount", ("Sen yokken tezgâhın kazandı", "Your stall earned while you were away") },
            { "offline.claim", ("Altını al", "Collect coins") },
            { "offline.double", ("2× al · Reklam", "Collect 2× · Ad") },
            { "save.retry", ("Kayıt başarısız. Tekrar dene.", "Could not save. Try again.") },
            { "gems.market", ("Elmas Pazarı", "Diamond Market") },
            { "gems.wardrobe", ("Şef Gardırobu", "Chef Wardrobe") },
            { "gems.wardrobe.desc", ("Şef şapkanın rengini seç", "Choose your chef hat color") },
            { "gems.colors", ("Renkler", "Colors") },
            { "gems.hat.desc", ("Şef şapkası", "Chef hat") },
            { "gems.equipped", ("Şu an giyiliyor", "Currently equipped") },
            { "gems.equipped.short", ("Giyildi", "On") },
            { "gems.equip", ("Giy", "Equip") },
            { "gems.dye.0", ("Klasik Beyaz", "Classic White") },
            { "gems.dye.1", ("Mercan Kırmızı", "Coral Red") },
            { "gems.dye.2", ("Buz Mavisi", "Frost Blue") },
            { "gems.dye.3", ("Mürdüm Moru", "Plum Purple") },
            { "gems.coins", ("Altın kesesi", "Coin pouch") },
            { "gems.coins.desc", ("Kasana {0} altın ekle", "Add {0} coins to your till") },
            { "gems.video", ("Video ödülü", "Video reward") },
            { "gems.video.desc", ("Video izle ve {0} elmas kazan", "Watch a video for {0} diamonds") },
            { "gems.watch", ("İzle", "Watch") },
            { "gems.loading", ("Açılıyor…", "Loading…") },
            { "gems.limit", ("Bugünkü ödüller alındı", "Today's rewards claimed") },
            { "gems.limit.short", ("Limit doldu", "Limit reached") },
            { "gems.limit.toast", ("Yarın tekrar gel", "Come back tomorrow") },
            { "gems.low", ("Elmasın yetersiz", "You need more diamonds") },
            { "map.title", ("BÖLGE HARİTASI", "WORLD MAP") },
            { "map.play", ("OYNA", "PLAY") },
            { "map.go", ("GİT", "GO") },
            { "map.open", ("Yeni bölge açıldı!", "New region unlocked!") },
            { "map.here", ("Buradasın", "You are here") },
            { "u.king", ("Ejder Kral'ı Çağır", "Summon the Dragon King") },
            { "region.won", ("BÖLGE FETHEDİLDİ!", "REGION CONQUERED!") },
            { "map.revisit", ("Ziyaret et", "Visit") },
            { "stars.reward", ("Bölge yıldızı · +{0} elmas", "Region star · +{0} diamonds") },
            { "q.wood", ("{0} odun taşı", "Deliver {0} logs") },
            { "q.douse", ("{0} yangın söndür", "Put out {0} fires") },
            { "q.caravan", ("{0} kervana servis et", "Serve {0} caravan") },
            { "quest.gems", ("Görev ödülü · +{0} elmas", "Quest reward · +{0} diamonds") },
            { "stars.goal", ("Kralı yen · 20 dalga savun · 500 kebap sat", "Defeat the King · Defend 20 raids · Sell 500 kebabs") },
            { "map.done", ("Tamamlandı", "Completed") },
            { "map.soon", ("Yakında", "Coming soon") },
            { "map.frontier", ("Yeni bölgeler yakında!", "New regions coming soon!") },
            { "map.frontier.body", ("Dağın ötesindeki yeni rotaları keşfediyoruz.", "We're exploring new routes beyond the peak.") },
            { "map.soon.long", ("Bu bölge hazırlanıyor. Yakında açılacak!", "This region is being prepared. Coming soon!") },
            { "map.locked", ("Önce {0} bölgesini tamamla", "Complete {0} first") },
            { "map.lockedbtn", ("Kilitli", "Locked") },
            { "map.progress", ("Açılışlar {0}/{1}", "Unlocks {0}/{1}") },
            { "map.goal", ("Hedef: köyü kur ve Ejder Kral'ı yen.", "Goal: build the village and defeat the Dragon King.") },
            { "map.chest", ("Hazine Sandığı", "Treasure Chest") },
            { "map.chest.d", ("İçinde {0} altın var.", "Holds {0} coins.") },
            { "map.chest.ready", ("Hazır! Ödülünü al.", "Ready! Claim your reward.") },
            { "map.chest.take", ("{0} altın al", "Take {0} coins") },
            { "map.chest.locked", ("{0} bitince açılır", "Opens after {0}") },
            { "map.chest.claimed", ("Toplandı", "Claimed") },
            { "map.chest.got", ("+{0} altın!", "+{0} coins!") },
            { "r.forest", ("Orman Köyü", "Forest Village") },
            { "r.forest.d", ("Kertenkele ve yavru ejderhaların ormanı. İlk kebapçı burada açılır.", "A forest of lizards and young dragons. The first kebab stall opens here.") },
            { "r.fire", ("Ateş Vadisi", "Fire Valley") },
            { "r.fire.d", ("Lav gölleri ve ateş püsküren ejderhalar.", "Lava lakes and fire-breathing dragons.") },
            { "r.ice", ("Buz Geçidi", "Frost Pass") },
            { "r.ice.d", ("Karlı dağ geçidi, buz ejderhalarının yurdu.", "A snowy mountain pass, home of the frost dragons.") },
            { "r.desert", ("Çöl Kervanı", "Desert Caravan") },
            { "r.desert.d", ("Kum fırtınaları ve aç kervanlar.", "Sandstorms and hungry caravans.") },
            { "r.peak", ("Ejder Dağı", "Dragon Peak") },
            { "r.peak.d", ("Ejder Kral’ın yuvası.", "The Dragon King's lair.") },
            { "q.unlock", ("Aç: {0}", "Open: {0}") },
            { "q.sell", ("{0} kebap sat", "Sell {0} kebabs") },
            { "q.hunt", ("{0} ejderha avla", "Hunt {0} dragons") },
            { "q.fast", ("{0} müşteriye hızlı servis yap", "Serve {0} customers fast") },
            { "q.upgrade", ("Demircide 1 geliştirme al", "Buy 1 upgrade at the smith") },
            { "q.wave", ("Bir ejderha dalgasını püskürt", "Fight off a dragon wave") },
            { "q.adana", ("{0} özel yemek sat", "Sell {0} specialty dishes") },
            { "q.claim", ("Ödülü al!", "Claim reward!") },
            { "menu.title", ("Ayarlar", "Settings") },
            { "menu.close", ("Kapat", "Close") },
            { "menu.version", ("Sürüm {0}", "Version {0}") },
            { "menu.privacy", ("Reklam gizlilik seçenekleri", "Ad privacy options") },
            { "menu.share", ("Paylaş", "Share") },
            { "menu.share.copied", ("Bağlantı kopyalandı", "Link copied") },
            { "menu.rate", ("Puanla", "Rate") },
            { "menu.rate.failed", ("Mağaza açılamadı", "Could not open the store") },
            { "share.text", ("Dragon Kebab Tycoon'da ejderha avlayıp kebapçı işletiyorum. Sen de köyünü kur ve ejderha saldırılarına karşı savun!",
                "I'm hunting dragons and running a kebab stall in Dragon Kebab Tycoon. Build your own village and defend it from dragon raids!") },
            { "exit.title", ("Oyundan çıkılsın mı?", "Exit the game?") },
            { "exit.body", ("İlerlemen kaydedilecek.", "Your progress will be saved.") },
            { "exit.stay", ("Oyuna dön", "Keep playing") },
            { "exit.leave", ("Çık", "Exit") },
            { "menu.privacy.policy", ("Gizlilik politikası", "Privacy policy") },

            // Tutorial
            { "tut.hunt", ("Ormana git, ejderhaları avla!", "Go to the forest and hunt dragons!") },
            { "tut.feed", ("Çiğ eti mangalın yanına bırak", "Drop the raw meat beside the grill") },
            { "tut.cook", ("Pişirmek için kesik çizgili karede dur", "Stand in the dashed square to cook") },
            { "tut.take", ("Pişen kebapları al", "Pick up the cooked kebabs") },
            { "tut.stock", ("Pişen kebapları tezgâha bırak", "Drop the cooked kebabs at the stall") },
            { "tut.register", ("Satış yapmak için kasa karesinde dur", "Stand in the register square to sell") },
            { "zone.cook", ("Pişir", "Cook") },
            { "zone.register", ("Kasa", "Register") },
            { "tut.money", ("Parayı topla", "Collect the money") },
            { "tut.unlock", ("Para biriktir, 2. ızgarayı aç!", "Save up and open the 2nd grill!") },

            // Combat
            { "crit", ("KRİTİK!", "CRIT!") },
            { "need.weapon", ("{0} gerekli!", "Needs {0}!") },
            { "fainted", ("Bayıldın! Köyde dinleniyorsun...", "You fainted! Resting in the village...") },
            { "combo", ("{0}x KOMBO!", "{0}x COMBO!") },
            { "boss.down", ("EJDER KRAL YENİLDİ!", "DRAGON KING DEFEATED!") },

            // Weapons
            { "w0", ("Satır", "Cleaver") },
            { "w1", ("Kılıç", "Sword") },
            { "w2", ("Balta", "Battle Axe") },
            { "w3", ("Altın Kılıç", "Golden Sword") },

            // Dragons
            { "d.Lizard", ("Kertenkele", "Lizard") },
            { "d.Whelp", ("Yavru Ejder", "Whelp") },
            { "d.Brute", ("Toprak Ejderi", "Earth Dragon") },
            { "d.FireDrake", ("Ateş Ejderi", "Fire Drake") },
            { "d.Elder", ("Ejder Kral", "Dragon King") },

            // Upgrades
            { "up.title", ("Demirci & Geliştirmeler", "Smith & Upgrades") },
            { "up.weapon", ("Silah", "Weapon") },
            { "up.bag", ("Sırt Sepeti", "Back Basket") },
            { "up.speed", ("Koşu Hızı", "Run Speed") },
            { "up.health", ("Can", "Health") },
            { "up.grill", ("Izgara Hızı", "Grill Speed") },
            { "up.taste", ("Lezzet (fiyat)", "Taste (price)") },
            { "up.popularity", ("Ün", "Popularity") },
            { "eff.popularity", ("Müşteri %{0} → %{1}", "Customers {0}% → {1}%") },
            { "customer.fast", ("Çok hızlı!", "Fast service!") },
            { "up.tower", ("Okçu Gücü", "Archer Power") },
            { "up.towerspeed", ("Okçu Atış Hızı", "Archer Fire Rate") },
            { "up.chef", ("Aşçı Ustalığı", "Chef Skill") },
            { "up.staffspeed", ("Komi Hızı", "Helper Speed") },
            { "up.staffbag", ("Komi Sepeti", "Helper Basket") },
            { "up.soldierpower", ("Asker Gücü", "Soldier Power") },
            { "up.soldierbag", ("Asker Sırt Sepeti", "Soldier Basket") },
            { "up.soldierhp", ("Asker Canı", "Soldier Health") },
            { "up.cashier", ("Kasiyer Hızı", "Cashier Speed") },
            { "trash", ("Çöp", "Trash") },
            { "u.lumber", ("Oduncu", "Lumberjack") },
            { "u.well", ("Su Kuyusu", "Water Well") },
            { "u.spring", ("Vaha Pınarı", "Oasis Spring") },
            { "u.ballista", ("Ejder Balistası", "Dragon Ballista") },
            { "peak.hint", ("Dalgalar burada daha güçlü!", "Waves are stronger here!") },
            { "hearth.won", ("ALTIN OCAK! Her yerde +%10 kazanç", "GOLDEN HEARTH! +10% income everywhere") },
            { "caravan.come", ("KERVAN GELDİ!", "A CARAVAN!") },
            { "desert.hint", ("Güneşte canın azalır, gölgede dinlen!", "The sun drains your health, rest in the shade!") },
            { "desert.hot", ("Güneş yakıyor! Gölgeye geç", "The sun is burning! Get into the shade") },
            { "u.shades", ("Gölgelikler", "Sun Sails") },
            { "lava.hint", ("Alev alan ızgaranın yanında dur!", "Stand by a burning grill!") },
            { "lava.flare", ("ALEV!", "FLARE!") },
            { "u.heaters", ("Izgara Mangalları", "Grill Braziers") },
            { "warm.hint", ("Ateşi odunla besle! Çamları kes.", "Feed the fire! Chop the pines.") },
            { "warm.low", ("Ateş sönüyor! Odun getir", "The fire is dying! Bring logs") },
            { "warm.out", ("Ateş söndü! Köy donuyor", "The fire is out! The village freezes") },
            { "warm.cold", ("Donuyorsun, canın azalıyor! Ateşe dön", "You're freezing, losing health! Back to the fire") },
            { "tab.you", ("Sen", "You") },
            { "tab.crew", ("Ekip", "Crew") },
            { "tab.shop", ("Dükkân", "Shop") },
            { "eff.cook", ("Pişirme %{0} → %{1}", "Cooking {0}% → {1}%") },
            { "up.ayran", ("Ayran Hızı", "Ayran Speed") },
            { "up.level", ("Sv {0}/{1}", "Lv {0}/{1}") },
            { "up.lv", ("Sv {0}", "Lv {0}") },
            { "up.max", ("MAKS", "MAX") },
            { "up.close", ("Kapat", "Close") },
            { "up.free", ("Reklam izle: bedava", "Watch ad: free") },
            { "eff.damage", ("Hasar {0} → {1}", "Damage {0} → {1}") },
            { "eff.capacity", ("Taşıma {0} → {1}", "Carry {0} → {1}") },
            { "eff.speed", ("Hız %{0} → %{1}", "Speed {0}% → {1}%") },
            { "eff.hp", ("Can {0} → {1}", "Health {0} → {1}") },
            { "eff.price", ("Kebap {0} → {1}", "Kebab {0} → {1}") },
            { "eff.tower", ("Ok hasarı {0} → {1}", "Arrow dmg {0} → {1}") },
            { "eff.max", ("En üst seviye", "Fully upgraded") },
            { "upgraded", ("{0} geliştirildi!", "{0} upgraded!") },

            // Ads
            { "ad.boost", ("2x Kazanç", "2x Income") },
            { "ad.watch", ("Reklam izle", "Watch ad") },
            { "ad.boost.on", ("2x  {0}", "2x  {0}") },
            { "ad.boost.got", ("3 dakika 2x kazanç!", "2x income for 3 minutes!") },
            { "ad.notready", ("Reklam hazır değil, biraz sonra dene", "Ad not ready, try again soon") },
            { "ad.free.got", ("Bedava geliştirme!", "Free upgrade!") },
            { "ad.revive", ("Hemen kalk (reklam)", "Get up now (ad)") },

            // Drive-thru
            { "drive.window", ("Servis Penceresi", "Service Window") },
        };
    }
}
