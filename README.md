<p align="center"><img src="docs/banner.svg" alt="Bat Cursor Windows by Hicim" width="100%"></p>

<p align="center">
<a href="https://github.com/Hicim/BatCursorWindows/releases/latest/download/Setup.exe"><img src="docs/install.svg" alt="Windows için indir · Setup.exe"></a>
<a href="https://github.com/Hicim/BatCursorWindows/releases/latest/download/BatCursorWindows-1.7.3.zip"><img src="docs/portable.svg" alt="Taşınabilir ZIP"></a>
</p>

<p align="center"><a href="#english">English</a> · <a href="CHANGELOG.md">Sürüm geçmişi</a> · <a href="https://github.com/Hicim/BatCursorWindows/issues/new/choose">Hata ve öneri</a> · <a href="https://discord.gg/K7csFMtSfv">Discord</a></p>

## Gece ve arkadaşları

Gece imlecini takip eder. Fareyi dinlendirdiğinde Pembe, Mavi, Nane, Tarçın ve Leylak da gelir. Altısı birlikte kelebek kovalar, top oynar veya bir pencereye baş aşağı asılıp uyur. Fareyi oynattığında arkadaşlar ayrılır.

<p align="center">
<img src="animasyonlar_sticker/21_greet.gif" width="106" alt="Gece selam veriyor">
<img src="animasyonlar_sticker/pink_22_heart.gif" width="106" alt="Pembe kalp gönderiyor">
<img src="animasyonlar_sticker/19_ball_bounce.gif" width="106" alt="Top sektirme">
<img src="animasyonlar_sticker/pink_24_dance.gif" width="106" alt="Dans">
</p>

### Windows’ta başla

1. [Setup.exe](https://github.com/Hicim/BatCursorWindows/releases/latest/download/Setup.exe) dosyasını indir ve çalıştır. Kurulum kullanıcı klasörüne yapılır, masaüstüne bir kısayol eklenir. Önce eski sürümü kapat.
2. Kurulum istemiyorsan [ZIP paketini](https://github.com/Hicim/BatCursorWindows/releases/latest/download/BatCursorWindows-1.7.3.zip) ayrı bir klasöre çıkar. **Bat Cursor Windows.exe** dosyasını aç.
3. Yarasaya sağ tıkla ve **Kontrol Panelini Aç** seçeneğini kullan. **Grup → Dene** ile beklemeden oyunları izle. **Bilgi → English** ile dili değiştir.

İlk açılışta Windows ile başlatma açık, oyunlarda otomatik duraklatma kapalıdır. İkisini de **Sistem** bölümünden değiştirebilirsin. Grup 10 dakika hareketsizlikten sonra toplanır.

Windows 10/11 ve .NET Framework 4.8 gerekir. Dosyalar dijital imzasızdır. Paneli kapattığında uygulama tepside kalır. Tamamen kapatmak için **Çıkış** seçeneğini kullan.

![Kontrol paneli](docs/panel.png)

<details><summary>Grup oyunları ve arkadaşlık hafızası</summary>

![Grup](docs/grup.png)
![Ekip](docs/ekip.png)

</details>

### Güncellemeler ve gizlilik

Başlangıçta GitHub üzerinden son kararlı sürüm denetlenir. Yeni sürüm varsa tepsi bildirimi gösterilir. Denetimi **Bilgi** bölümünden kapatabilirsin. Kurulum kullanıcı onayıyla yapılır. İsimler, puanlar ve tercihler yerel `settings.json` dosyasında kalır. Hata ve istek formları tarayıcıda açılır. Herkese açık bildirimlere kişisel bilgi yazma.

![Bilgi](docs/bilgi.png)

## English

Six pixel bats share your Windows desktop. Choose your follower, rename friends, adjust speed and try group activities. The bats can pause automatically during games.

[Download Setup.exe](https://github.com/Hicim/BatCursorWindows/releases/latest/download/Setup.exe) or extract the portable ZIP and run **Bat Cursor Windows.exe**. Windows startup is enabled and game pause is disabled by default. Change both in System. Requires Windows 10/11 and .NET Framework 4.8. Builds are unsigned. Select **Bilgi → English** and confirm the restart. You can disable the GitHub update check under **About**. Reports are submitted in your browser.

![English interface](docs/english.png)

## Derleme / Build

Windows PowerShell ve .NET Framework 4.8 ile proje klasöründe çalıştır.

```powershell
.\build.ps1
.\package.ps1
```

Yeni sürüm için `.\next-release.ps1` komutunu bir kez çalıştır. Son sürüm hanesi bir artar ve paketler yeniden oluşturulur. Normal derlemeler sürümü değiştirmez.

Çıktılar / Outputs · `dist/Setup.exe` · `dist/BatCursorWindows-1.7.3.zip`

Kurulumu kaldırmak için otomatik başlatmayı devre dışı bırak, uygulamadan çık ve masaüstü kısayoluyla birlikte `%LOCALAPPDATA%\Programs\Bat Cursor Windows` klasörünü kaldır. Eski kurulumlar aynı dizinde tarihli yedek olarak kalabilir. Ayarlarını saklamak istersen önce settings.json dosyasını yedekle.
