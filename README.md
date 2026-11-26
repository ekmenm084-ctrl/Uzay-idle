# 🚀 Project AstroCore — Idle Space Colony & Drone Mining

![Unity](https://img.shields.io/badge/Unity-6000.6.6f1-black?logo=unity)
![Render Pipeline](https://img.shields.io/badge/Render_Pipeline-URP_17.6-blue)
![Platform](https://img.shields.io/badge/Platform-Android_%7C_iOS-3DDC84?logo=android)
![Genre](https://img.shields.io/badge/Genre-3D_Isometric_Idle_Tycoon-purple)

**Project AstroCore**, uzak gezegenlere otonom madencilik üsleri kurduğunuz, uçan drone filolarıyla nadir kristalleri işleyip kargo roketleriyle galaksiye ihraç ettiğiniz **3D İzometrik Low-Poly Mobil Idle Tycoon** oyunudur.

> 📌 **Geliştirme Rehberi:** Projenin uçtan uca yazılım mimarisi, Idle ekonomi formülleri ve 34 maddelik detaylı görev kırılımı için [**`implementation_plan.md`**](./implementation_plan.md) dosyasına göz atın.

---

## 🎮 Çekirdek Oynanış Döngüsü (Core Loop)

```mermaid
flowchart LR
    Mine["⛏️ Maden Kuyusu\n(Ham Kristal Çıkarır)"] -->|"🤖 Otonom Drone\nTaşıma Hattı"| Refinery["🔥 Rafineri\n(Enerji Külçesine İşler)"]
    Refinery -->|"📦 Yükleme"| Rocket["🚀 Kargo Roketi\n(Yörüngeye İhracat)"]
    Rocket -->|"💰 Galaktik Kredi"| Upgrade["⬆️ Yükseltme & Tech Tree\n(Hız, Kapasite, Yeni Drone)"]
    Upgrade --> Mine
    Upgrade -.->|"🌌 Koloni Değeri Dolunca"| Prestige["🪐 Warp Jump (Prestige)\nYeni Gezegen & Kalıcı Çarpan"]
    Prestige -.-> Mine
```

* **3'lü Darboğaz Yönetimi:** Kazım hızı, Drone taşıma kapasitesi ve Rafineri/Roket ihracat hızını dengeleyerek saniye başına üretimi (`/sn`) maksimize edin.
* **Çevrimdışı Büyüme (Offline Earnings):** Oyundan çıktığınızda koloniniz darboğaz verimliliğine göre üretmeye devam eder.
* **Gezegenler Arası Göç (Warp Jump):** Koloniniz olgunlaştığında **Warp Çekirdekleri** toplayarak Kızıl Çöl'den Buzul Uydulara ve Volkanik Asteroidlere kalıcı gelir çarpanlarıyla yelken açın.

---

## 🛠️ Teknoloji Yığını ve Mimari

| Katman | Teknoloji / Yaklaşım |
| :--- | :--- |
| **Oyun Motoru** | Unity 6 (`6000.6.6f1`) |
| **Grafik Hattı** | Universal Render Pipeline (`URP 17.6.0`) — Mobil Performans Odaklı |
| **Girdi Sistemi** | Unity `InputSystem` (`1.20.0`) — Dokunmatik Pan, Pinch-to-Zoom & Tap Boost |
| **Arayüz (UI)** | `uGUI` + `TextMeshPro` + `SafeArea` Mobil Çentik Desteği |
| **Veri Mimarisi** | `ScriptableObject` tabanlı Veri Odaklı Tasarım (Sıfır sabit kodlanmış denge verisi) |
| **İletişim** | Merkezi `EventBus` ile gevşek bağlı (decoupled) modüller |
| **Matematik & Kayıt** | Özel `BigNumber` (`1.5K`, `2.4M`, `aa`, `ab`) + Atomik Yedekli JSON `SaveManager` |

---

## 📂 Proje Dizin Yapısı

```text
.
├── .github/                        # GitHub Issue formları ve Pull Request şablonu
├── idle proje/                     # Unity 6 ana proje klasörü
│   ├── Assets/
│   │   ├── _Game/                  # Tüm özgün oyun kodları, veriler, sahneler ve prefab'lar
│   │   └── Settings/               # URP Mobil & PC render profilleri
│   ├── Packages/                   # Unity Package Manager bağımlılıkları
│   └── ProjectSettings/            # Proje ve platform ayarları
├── scripts/
│   ├── github-roadmap-data.json    # 16 Label, 8 Milestone ve 34 Issue veri tabanı
│   └── setup-github.ps1            # GitHub proje yönetimini tek komutla kuran otomasyon betiği
├── .gitattributes                  # Git LFS ve Unity YAML satır sonu kuralları
├── .gitignore                      # Unity 6 klasör ve geçici dosya filtreleri
├── implementation_plan.md          # Baştan sona teknik mimari ve görev takip planı
└── README.md                       # Proje tanıtım ve kurulum kılavuzu
```

---

## 🗺️ Yol Haritası (Milestones)

| Kod | Milestone | Sürüm Hedefi | Kapsam |
| :--- | :--- | :--- | :--- |
| **M0** | Repo, Altyapı ve Temel Mimari | `v0.1.0-setup` | Git/LFS, `_Game` klasörleri, `BigNumber`, `EventBus`, URP Kamera (`#1`–`#4`) |
| **M1** | Çekirdek Üretim & Drone Döngüsü | `v0.2.0-core-loop` | Greybox Maden, Otonom Drone State Machine, Rafineri, Roket (`#5`–`#9`) |
| **M2** | Ekonomi & Darboğaz Matematiği | `v0.3.0-economy` | `EconomyManager`, `x1/x10/xMax`, `Lv.10/25/50` çarpanları (`#10`–`#13`) |
| **M3** | Mobil UI / HUD & Dokunmatik Kamera | `v0.4.0-ui-ux` | Dokunmatik Pan/Zoom, Safe Area HUD, Alt Upgrade Çekmecesi (`#14`–`#18`) |
| **M4** | Kayıt & Çevrimdışı Kazanç | `v0.5.0-persistence` | Yedekli JSON Save/Load, Offline Kazanç motoru ve Popup (`#19`–`#22`) |
| **M5** | Araştırma Ağacı & Gezegen Prestige | `v0.6.0-progression` | Tech Tree, Warp Jump Prestige, Çoklu Gezegenler, Görevler (`#23`–`#26`) |
| **M6** | 3D Low-Poly Görsel, VFX & Ses | `v0.7.0-polish` | 3D Modeller, Lazer/Roket VFX, Squash & Stretch, Ses/Müzik (`#27`–`#30`) |
| **M7** | Optimizasyon & Mağaza Çıkışı | `v1.0.0-release` | Object Pooling, 60 FPS/Pil Modu, Tutorial, Android APK/AAB (`#31`–`#34`) |

---

## ⚙️ Hızlı Başlangıç ve GitHub Kurulumu

### 1. Projeyi Unity'de Açma
1. **Unity Hub** üzerinden `Add -> Add project from disk` seçeneğine tıklayın.
2. Bu dizindeki `idle proje` klasörünü seçin (**Unity `6000.6.6f1`** sürümü kullanılır).

### 2. GitHub Labels, Milestones ve Issues Otomasyonu
Depoyu GitHub'a bağladıktan sonra tüm etiketleri, kilometre taşlarını ve 34 görevi otomatik oluşturmak için PowerShell'de:

```powershell
# Önce doğrulama (test) modunda kontrol edin:
.\scripts\setup-github.ps1 -DryRun

# GitHub CLI (gh auth login) açıkken tüm yapıyı GitHub'a yükleyin:
.\scripts\setup-github.ps1
```

---

## 🌿 Git Dal (Branch) ve Katkı Kuralları

* **`main`**: Sadece test edilmiş, hatasız çalışan kararlı sürümler.
* **`develop`**: Aktif geliştirme entegrasyon dalı.
* **`feat/<issue-no>-<kisa-aciklama>`**: Her görev kendi dalında geliştirilir (Örn: `feat/7-drone-state-machine`) ve Pull Request ile birleştirilir.
* Commit mesajlarında **Conventional Commits** (`feat:`, `fix:`, `balance:`, `refactor:`, `docs:`) standardı kullanılır.
