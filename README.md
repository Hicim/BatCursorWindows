<p align="center"><img src="docs/banner.svg" alt="Bat Cursor Windows by Hicim" width="100%"></p>

<p align="center">
<a href="https://github.com/Hicim/BatCursorWindows/releases/latest/download/Setup.exe"><img src="docs/install.svg" alt="Windows için indir · Setup.exe"></a>
</p>

<p align="center"><a href="#english">English</a> · <a href="CHANGELOG.md">Sürüm geçmişi</a> · <a href="https://github.com/Hicim/BatCursorWindows/issues/new/choose">Hata ve öneri</a> · <a href="https://discord.gg/K7csFMtSfv">Discord</a></p>

## Gece ve arkadaşları

**Bat Life 2.0.9** · 62 animasyon. Hareketler menüsünde pencereye tutunmayı açıp bir pencereyi başlık çubuğundan sürükle. Grup menüsünde Kelebek kovalamaca veya Mevsimsel hareketler seçeneğini dene.

**Sistem → Canlı FPS sayacını göster** seçeneğiyle güncelleme hızını, FPS hedefini ve saniyedeki poz değişimini takip edebilirsin. Hareketsizken güç tasarrufu için hız düşer.

Gardırop sekmesinde Pembe ve Leylak için aksesuar seç. Etkileşim sekmesinde yeni tepkileri dene. Takipçinin başını tıklamadan sağa sola okşa.

Gece imlecini takip eder. Fareyi dinlendirdiğinde Pembe, Mavi, Nane, Tarçın ve Leylak da gelir. Altısı birlikte kelebek kovalar, top oynar veya bir pencereye baş aşağı asılıp uyur. Fareyi oynattığında arkadaşlar ayrılır.

<p align="center">
<img src="animasyonlar_sticker/21_greet.gif" width="106" alt="Gece selam veriyor">
<img src="animasyonlar_sticker/pink_22_heart.gif" width="106" alt="Pembe kalp gönderiyor">
<img src="animasyonlar_sticker/19_ball_bounce.gif" width="106" alt="Top sektirme">
<img src="animasyonlar_sticker/pink_24_dance.gif" width="106" alt="Dans">
</p>

### Windows’ta başla

1. Yukarıdaki **Windows için indir** düğmesine bas ve indirilen **Setup.exe** dosyasını aç.
2. Kurulumu onayla. Uygulama açılır ve masaüstüne **Bat Cursor Windows** kısayolu eklenir.
3. Yarasaya sağ tıkla ve **Kontrol Panelini Aç** seçeneğini kullan. **Grup → Dene** ile beklemeden oyunları izle. **Sistem → English** ile dili değiştir. **Sistem → Öğreticiyi başlat** ile yedi adımlı turu tekrar açabilirsin.

İlk açılışta Windows ile başlatma açık, oyunlarda otomatik duraklatma kapalıdır. İkisini de **Sistem** bölümünden değiştirebilirsin. Fare 3 dakika hareketsiz kalınca tekli keşif başlar, 6 dakika dolunca grup toplanır. Varsayılan Ayarlar düğmesi isimlerini ve anılarını korur.

Windows 10/11 ve .NET Framework 4.8 gerekir. Dosyalar dijital imzasızdır. Paneli kapattığında uygulama tepside kalır. Tamamen kapatmak için **Çıkış** seçeneğini kullan.

![Kontrol paneli](docs/panel.png)

<details><summary>Grup oyunları ve arkadaşlık hafızası</summary>

![Grup](docs/grup.png)
![Ekip](docs/ekip.png)

</details>

### Güncellemeler ve gizlilik

Başlangıçta GitHub üzerinden son kararlı sürüm denetlenir. Yeni sürüm varsa Setup.exe indirilir, GitHub SHA-256 değeri ve sürüm numarası doğrulanır. Ardından uygulama ayarları korunarak güncellenir ve yeniden açılır. Denetimi **Bilgi** bölümünden kapatabilirsin. İsimler, puanlar ve tercihler yerel `settings.json` dosyasında kalır. Hata ve istek formları tarayıcıda açılır. Herkese açık bildirimlere kişisel bilgi yazma.

![Bilgi](docs/bilgi.png)

## English

Use Wardrobe to customize Pembe and Leylak. Preview reactions under Interact. Stroke the head without clicking.

In System, enable the live counter to see updates per second, target FPS and pose changes per second. Idle animations save power by updating less often. Six pixel bats share your Windows desktop. Choose your follower, rename friends, adjust speed and try group activities. The bats can pause automatically during games.

Click the download button above, run **Setup.exe** and confirm. Setup adds a desktop shortcut and opens the app. Windows startup is enabled and game pause is disabled by default. Change both in System. Requires Windows 10/11 and .NET Framework 4.8. Builds are unsigned. Select **Sistem → English** and confirm the restart. New releases are automatically downloaded, verified and installed at startup. Disable automatic updates under **About**. Reports are submitted in your browser.

![English interface](docs/english.png)

## Derleme / Build

Windows PowerShell ve .NET Framework 4.8 ile proje klasöründe çalıştır.

```powershell
.\build.ps1
.\package.ps1
```

Yeni sürüm için `.\next-release.ps1` komutunu bir kez çalıştır. Son sürüm hanesi bir artar ve paketler yeniden oluşturulur. Normal derlemeler sürümü değiştirmez.

Çıktı / Output · `dist/Setup.exe`

Kaldırma için **Ayarlar → Uygulamalar → Yüklü uygulamalar → Bat Cursor Windows → Kaldır** seçeneğini kullan. Kaldırma ayarları da siler. / Uninstall from Windows Settings → Apps → Installed apps. This also removes preferences.
