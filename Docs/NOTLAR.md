# MINI RACERS - Notlar

## Klasörler
- `Assets/Scripts`: oyunun kodu, `Assets/Scripts/Editor`: Tools menüsündeki kurulum ve test araçları
- `Assets/Resources`: kodun adıyla açtığı resimler (butonlar, simgeler, çark, yükleme ekranı), `Skins`: arabalar, `Trails`: egzozlar
- `Assets/Scenes`: **MainMenu** (ilk sahne), **GameScreen** (Yeşil Vadi), **SnowTrack** (Kar Zirvesi)
- Ana menünün **butonları sahnede** durur (IntroUI altında), Play'e basmadan taşınabilir
- Menü pencereleri (pist seçme, mağaza, ayarlar, görevler, günlük ödül, çark) sahnede değil, **kodla** kurulur. Ortak parçalar `UiKit.cs` içinde (`MenuWindow`, `Label`, `Framed`, `MakeButton`)

## Yapıldı
- Yarış: 5 rakip, 5 tur, Pit Lap kuralı, güçler, geri alma, gece yarışı, telefon kontrolleri, tutorial, sonuç tablosu
- Coin, mağaza (arabalar, egzozlar, yetenekler), günlük ödül, günlük görevler, İngilizce / Türkçe

### 29 Aralık 2026
- **İkinci pist: Kar Zirvesi** (`SnowTrack` sahnesi): iki U dönüşü, zikzak, pit yolu, kar yağışı (`SnowFall.cs`), gece hali, kendi mini haritası ve kendi en iyi turu
  - Pistlerin listesi `Tracks.cs` içinde. OYNA önce pist seçme penceresini açar (`TrackMenu.cs`), sonra zorluk gelir
  - Kurallar iki yöne de çalışır: ilk pistte arabalar sola, karlı pistte sağa başlar (`RaceManager.Forward`)
- **Sonuç ekranında 2 KAT COIN**: videodan sonra yarış ödülü bir kez daha verilir (`RaceManager.cs` > `DoubleCoins`)
- **Klavyeyle test**: Simulator görünümünde de klavye çalışır (`MobileControls.cs`)
- X'i olan pencerelerden GERİ butonu kaldırıldı
- 3-2-1 videosu açılmazsa ya da donarsa oyun rakamları kendisi çizer (`CountdownVideo.cs`). Önceden ilk karesi ekranda asılı kalıyordu
- **Ana menü düzeni toparlandı** (`MainMenu.cs` > `Arrange`): ortada büyük OYNA, altında MAĞAZA ve NASIL OYNANIR, sol altta ÇIKIŞ. Butonların simgesi var
  - Renk görevi anlatır: yeşil = oyna, turuncu = mağaza, mavi = yardım, kırmızı = kapat / çık
  - Sağda **YENİ kartı** (`NewsCard.cs`): alınmamış yeni arabalar ve egzozlar sırayla görünür, dokununca mağaza tam o parçada açılır
  - Bütün pencerelerin sağ üstünde kırmızı X var
- **Şans çarkı** (`LuckyWheel.cs`): günde 1 bedava + 3 videolu çevirme, ödüller coin. Şanslar dosyanın başındaki listede, toplamı 100. Pencerede de yazıyor (videodan önce görünmesi gerekiyor)
- **Yükleme ekranı** (`LoadingScreen.cs`): seçili araba yolda ilerler, arkasından seçili egzoz çıkar, altında ipucu yazar. İpuçları dosyanın başında (`TipsEn`, `TipsTr`, sıraları aynı olmalı)
- **Ayarlar** (`SettingsMenu.cs`): müzik ve ses için kaydırma çubuğu (`UiSlider.cs`), titreşim, çarpma sarsıntısı, dil, telefon butonlarının tarafı
- **Çarpma hissi** (`CrashFeel.cs`): kamera sarsılır, telefon titrer (`Haptics.cs`), sert çarpmada ekranın kenarı kızarır
- **8 yeni araba**: Panda, Karpuz, Damalı, Sakura, Deniz Kızı, Retro, Unicorn, Anka
- **8 yeni egzoz**: Pembe, Mavi, Zehirli ve Renkli Duman, Kar Tanesi, Müzik, Çiçek, Şimşek
- Oyun ilk açılışta telefonun dilini kullanır (Türkçe değilse İngilizce)
- Düzeltilenler: KOLAY ve DEVAM ET çubuklarının yarısı saydamdı, Nasıl Oynanır'daki ÖĞRETİCİ butonunda OYNA yazıyordu, menüdeki alevler arabadan ayrı duruyordu, EN | TR yazıları ortada değildi
- Üç parmakla dokununca yarışın üstüne açılan Unity hata ayıklama penceresi kapatıldı (`GameInput.cs`). Sadece Unity'de ve test sürümünde çıkıyordu

- Temizlik: `MainMenu` sahnesindeki eski pist kopyası, kullanılmayan jpeg'ler, eski yol ağı dosyaları, Unity'nin örnek dosyaları, eski menüyü kuran `MainMenuSetup.cs` ve iç içe duran ikinci proje kopyası silindi

## Nasıl yapılır?

### Bilgisayarda test etmek
- **Simulator** görünümü (telefon gibi): gaz otomatik. `A` `D` ya da `←` `→` yön, `S` ya da `↓` fren ve geri, `BOŞLUK` güç, `R` geri alma, `ESC` duraklat. Çalışmazsa önce oyun görüntüsüne bir kez tıkla
- **Game** görünümü (bilgisayar gibi): `W` gaz, gerisi aynı. Simulator yazısının olduğu listeden seçilir

### Yeni pist eklemek
1. Resim: 2688 x 1512 piksel (dünyada 160 x 90 m). `Assets/img/Background` içine, gece hali `Assets/Resources` içine
2. `Assets/Editor/Tracks/SnowTrack.json` dosyasını kopyala. İçinde yolun iki kenarı, bariyerler, yol noktaları, pit yolu ve başlangıç yerleri var. Noktalar 1344 piksel genişliğe göre yazılır (resimdeki pikselin yarısı)
   - `waypoints`: ilk nokta bitiş çizgisinden epey sonra, **son nokta PIT IN'den önce** olmalı, yoksa rakipler pite girmez
   - `pitBlocker` + `pitBlockerAngle`: pit girişini kapatan görünmez duvar. Yeşil Vadi'dekinin (34,26 / -24,35 / -13,094°) aynadaki hali; yola taşmamalı
   - `solids`: pistin ortasındaki kapalı alanlar. Aralarında araba geçecek boşluk kalırsa kestirme olur, lastik duvarıyla birleştir
   - `forward`: arabalar başlangıçta sağa gidiyorsa 1, sola gidiyorsa -1
3. `TrackSceneBuilder.cs` içine `Snow()` gibi bir satır ekle, Unity'de **Tools > Tracks** menüsünden çalıştır. Sahneyi, duvarları ve rakiplerin sürüş alanını kendisi kurar
4. `Tracks.cs` > `All` listesine pisti ekle, `Assets/Resources` içine küçük resmini (`Track...`) ve mini haritasını (`MiniMap...`) koy

### Ana menü butonlarını değiştirmek
- `MainMenu` sahnesini aç, butonu Hierarchy'de `IntroUI` altında bul, taşı, Ctrl + S ile kaydet
- İlk haline dönmek için butonu sil, **Tools > Menu > Rebuild Menu Buttons** çalıştır

### Yeni araba eklemek
1. Resim: 864 x 1152 piksel, arkası saydam, burnu yukarıda. `SkinRed.png` ile aynı yerde ve aynı boyda olmalı
2. `Assets/Resources/Skins/Skin<Ad>.png` olarak kaydet. Import ayarı `SkinRed` ile aynı: Sprite (Single), **Pixels Per Unit 50**
3. `Garage.cs` > `Skins` listesine fiyat sırasına göre bir satır ekle:
   `new Skin("Ad", "ENGLISH", "TÜRKÇE", 1500, Tier.Rare) { fresh = true },`
- `fresh = true` olanlar mağazada YENİ etiketi alır ve ana menüdeki kartta görünür. Bir sonraki sürümde eskilerden silmeyi unutma

### Yeni egzoz eklemek
1. Mağaza resmi: `Assets/Resources/Trails/Trail<Ad>.png` (432 x 576)
2. Tek parçacık resmi: `Assets/Resources/Trails/Part<Ad>.png` (128 x 128)
3. `Garage.cs` > `Exhausts` listesine satır (`{ exhaust = true, fresh = true }`), `CarSmoke.cs` > `PictureOf` ve `ColorOf` içine resim ve renk, `Restyle` içine boyu ve sıklığı

### Yeni pencere veya yazı eklemek
- Pencere: `MenuWindow` sınıfından türet (`Build` = parçalar, `Refresh` = yazılar), `MainMenu.AddWindows` içinde `MenuWindow.Create` ile oluştur. Örnek: `WheelWindow`
- Yazı kutusunun yüksekliği harf boyunun **1,65 katı** olmalı, yoksa yazı kendiliğinden küçülür (bu yazı tipinin satırları çok yüksek)
- Her yazı iki dilde: `Loc.T("ENGLISH", "TÜRKÇE")`

### Fiyat ve ödül ayarları
- Yarış ödülleri (100 / 70 / 50), araba ve egzoz fiyatları: `Garage.cs`
- Günlük ödül: `DailyReward.cs`, görevler: `Missions.cs`, çark: `LuckyWheel.cs`

### Test araçları (Unity'de Tools menüsü)
- **Shop Test > Give 5000 Coins**, **Own All Cars And Exhausts**, **New Wheel Spins**, **Reset Coins And Skins**
- **Reset Rewards, Missions, Best Lap, Settings**, **Show Tutorial Again**
- **Android > Build APK**, **Build And Run On Phone (USB)**

## Yapılacaklar
- [ ] Telefonda deneme (APK): karlı pist, titreşim, sarsıntının gücü, yazı boyutları
- [ ] **Reklam bağlı değil**: `Ads.cs` şu an ödülü hemen veriyor. Gerçek reklam (AdMob) bağlanınca sadece bu dosya değişecek
