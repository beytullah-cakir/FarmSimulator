# FarmGame – CrazyGames reklam entegrasyonu

- Resmî Unity SDK 5.33.0: https://sdk.crazygames.com/UnityCrazySDK.unitypackage
- Doküman: https://docs.crazygames.com/sdk/video-ads/
- Gereksinimler: https://docs.crazygames.com/requirements/ads/
- `RewardedAdsManager`, CrazySDK'yi Start sırasında başlatır. Mobil LevelPlay başlatılmaz; mevcut sahne script referansı korunur.
- Reklam alanı dolunca oyun durur ve aynı boyut/stilde “Reklam izle / Vazgeç” seçenekleri açılır. SDK çağrısı yalnızca onaydan sonra yapılır.
- Ödül yalnızca başarı callback'inde bir kez verilir. İptal/hata ödül vermez ve alanı korur. Alanı terk edip yeniden girerek tekrar denenir.
- Basic Launch `adsDisabledBasicLaunch` hatasında teklif alanı gizlenir ve yeni alanlar üretilmez. Normal oyun devam eder.
- İlk teklif en erken 60 saniye; sonraki teklif en erken 90 saniye sonra oluşur. Bunlar SDK reklam sıklığı limitinden bağımsız oyun tercihidir.
- SDK'nin `AdModule.cs` dosyasındaki küçük yerel değişiklik, sesi istek anında değil `adStarted` sırasında kapatır. SDK güncellenirken bu düzeltme kontrol edilmelidir.
- WebGL ön derleme adımı Gzip sıkıştırmasını uygular; yayın için uygun olmayan Development Build'i açıklayıcı hatayla durdurur.

## Doğrulama

Unity Play Mode'da SDK simülasyonu ile:
- İptal: 0 ödül, 1 kapanış; önceki 0.75 oyun hızı ve 0.6 ses seviyesi geri geldi.
- Başarı: tam 1 ödül; reklam sırasında oyun hızı ve ses 0; ardından önceki değerler geri geldi.
- Zorlanmış reklam hatası: ek ödül yok; hata mesajı ve devam düğmesi çalıştı. Ses istek sırasında değişmedi.
- Gerçek CoinAd prefab'ı: iptal alanı korudu; başarılı reklam prefab'da tanımlı 1200 coin'i verdi ve alanı sildi.
- Dikey Game View'da onay metni ve iki düğme görünür durumda doğrulandı.
- C# derlemesi ve Console hata kontrolü temiz.

Henüz WebGL çıktı derlemesi veya CrazyGames Developer Portal üzerinde gerçek reklam testi yapılmadı. Yayından önce Portal önizlemesinde başarı, reklam bulunamaması, adblock ve Basic Launch akışlarını doğrulayın. Editor'deki reklamlar simülasyondur.
