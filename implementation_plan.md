# Project AstroCore — Kapsamlı Uygulama ve Geliştirme Planı (`implementation_plan.md`)

> [!IMPORTANT]
> **Tek Doğruluk Kaynağı (Single Source of Truth):** Bu belge, **Project AstroCore (Uzay Kolonisi ve Otonom Drone Madenciliği)** mobil idle oyununun sıfırdan mağaza çıkışına (`v1.0.0`) kadar olan tüm oyun tasarımı, yazılım mimarisi, ekonomi matematiği, GitHub iş akışı ve adım adım görev listesini içerir. Her geliştirme oturumunda hangi aşamada olduğumuzu takip etmek için bu dosya güncellenir.

---

## 1. Oyun Vizyonu ve Çekirdek Tasarım (Game Design Pillar)

| Özellik | Seçilen Karar / Varsayılan | Notlar |
| :--- | :--- | :--- |
| **Çalışma Adı** | **Project AstroCore** *(Idle Planet Outpost)* | İstediğimiz zaman nihai mağaza adıyla değiştirebiliriz |
| **Tür** | 3D İzometrik Mobil Idle Tycoon & Kaynak Yönetimi | Tek elle oynanabilir, çevrimdışı büyüyen koloni |
| **Oyun Motoru** | Unity 6 (`6000.6.6f1`) — Universal Render Pipeline (`URP 17.6.0`) | Mobil (`Android` / `iOS`) odaklı |
| **Kamera & Ekran** | **3D İzometrik (Orthographic ~35°–45°)** · **Dikey (Portrait 9:16, 1080x1920)** | Parmakla kaydırma (Pan) ve yakınlaştırma (Pinch Zoom) |
| **Arayüz (UI)** | **uGUI (`Canvas` + `TextMeshPro`)** | Mobil HUD animasyonları ve bina üstü World-Space barlar için ideal |
| **Görsel Stil** | Stilize Low-Poly Bilim Kurgu + Parlayan Kristaller (URP Bloom) | Karakter iskelet animasyonu (rigging) gerektirmez; uçan drone ve roket odaklı |

### 1.1 Çekirdek Oynanış Döngüsü (Core Loop)

Oyunun 30 saniyelik, 10 dakikalık ve çok günlük döngüsü birbirini besleyen 4 halkadan oluşur:

```mermaid
flowchart LR
    A["1. Maden Kuyusu\n(Ham Kristal Üretir)"] -->|"Otonom Drone\nAlır & Taşır"| B["2. Rafineri\n(Cevheri İşler & Değer Katlar)"]
    B -->|"Taşıyıcı Band / Drone"| C["3. Kargo Roketi\n(Yörüngeye İhraç Eder)"]
    C -->|"Galaktik Kredi (GC)"| D["4. Yükseltme & Genişleme\n(Hız, Kapasite, Yeni Kuyu/Drone)"]
    D -->|"Üretimi Katlar"| A
    D -.->|"Koloni Değeri Dolunca\n(Prestige / Warp Jump)"| E["5. Yeni Gezegene Göç\n(Kalıcı Warp Çekirdeği Çarpanı)"]
    E -.-> A
```

1. **Mikro Döngü (Her 3–10 saniye):** Maden kuyuları gezegen yüzeyinden ham kristal çıkarır → Otonom drone'lar maden ile üs arasında mekik dokuyarak cevheri Rafineriye taşır → Oyuncu isterse binalara/drone'lara dokunarak **Tap Boost (Geçici Hızlandırma)** verir.
2. **Orta Döngü (Her 1–5 dakika):** Kargo roketi dolunca geri sayımla yörüngeye fırlatılır ve yüklü **Galaktik Kredi (GC)** bırakır → Oyuncu **3'lü Darboğazı** (Kazım Hızı ↔ Drone Taşıma Hızı ↔ Rafineri/Roket Kapasitesi) dengeleyerek binaları yükseltir (`Lv.10`, `Lv.25`, `Lv.50` çarpan eşiklerini açar).
3. **Makro Döngü (Saatlik / Günlük):** Yeni maden damarları (Kobalt, İridyum, Kuantum Kristali), Bilim Laboratuvarı araştırmaları (Tech Tree) ve oyundan çıkıp geri dönünce biriken **Çevrimdışı Kazanç (Offline Earnings)** toplanır.
4. **Meta Döngü (Prestige — Warp Jump):** Koloni hedef değere ulaştığında oyuncu kolonisini yörünge şirketine devredip **Warp Çekirdeği (Quantum Cores)** kazanır ve daha egzotik, daha yüksek çarpanlı yeni bir gezegene (Kızıl Çöl → Buzul Uydu → Volkanik Kuşak → Kristal Asteroid) geçer.

---

## 2. Yazılım Mimarisi ve Klasör Standartları

İlk büyük oyun projesinde projenin büyüdükçe karmaşıklaşmasını ("spagetti kod" olmasını) engellemek için **5 Altın Mimari Kural** uygulayacağız:

1. **İzolasyon (`Assets/_Game/`):** Dışarıdan indirilen tüm 3D model, ses veya eklentiler `Assets/ThirdParty/` altında durur; bizim yazdığımız her satır kod ve oluşturduğumuz her prefab `Assets/_Game/` içindedir.
2. **Veri Odaklı Tasarım (`ScriptableObject`):** Hiçbir madenin fiyatı, üretim süresi veya drone hızı C# kodunun içine sabit (`hardcoded`) yazılmaz. Her bina, kaynak, araştırma ve gezegen birer `ScriptableObject` veri dosyasıdır.
3. **Olay Tabanlı İletişim (`EventBus` / C# `event`):** Üretim binaları veya drone'lar UI panellerini doğrudan tanımaz. Ekonomi değiştiğinde `EconomyEvents.OnCurrencyChanged` tetiklenir, HUD sadece bu olayı dinleyip ekrandaki yazıyı günceller.
4. **Tek Sorumluluk (`Single Responsibility`):** Örneğin `MiningNodeController` sadece üretim zamanlayıcısını ve depodaki cevher miktarını yönetir; nasıl görüneceğini `MiningNodeView`, sesini `AudioManager`, kaydını `SaveManager` halleder.
5. **Büyük Sayı Güvenliği (`BigDouble`):** Idle oyunlarda standart `int` (`2.14 Milyar`) sınırı ilk saatte aşılır. Tüm para ve kaynak miktarları `BigNumber` (`double mantissa + int exponent`) yapısıyla tutulur ve `1.25K`, `4.80M`, `9.10B`, `2.40T`, `15.2aa` formatında gösterilir.

### 2.1 Hedef Klasör Ağacı (`idle proje/Assets/_Game/`)

```text
idle proje/Assets/
├── _Game/
│   ├── Art/                    # Malzemeler (Materials), Modeller, Renk Paleti, Shader'lar
│   ├── Audio/                  # Müzik ve SFX klipleri + MainAudioMixer.mixer
│   ├── Data/                   # ScriptableObject veri asset'leri
│   │   ├── Buildings/          # Extractor_Tier1.asset, Refinery_Main.asset, Launchpad.asset
│   │   ├── Drones/             # HarvesterDrone_Mk1.asset
│   │   ├── Planets/            # Planet_01_RedDust.asset, Planet_02_CryoMoon.asset
│   │   ├── Resources/          # Ore_Iron.asset, Ore_Cobalt.asset, Ore_Quantum.asset
│   │   └── Upgrades/           # TechTree araştırma kartları
│   ├── Prefabs/                # Sahneye yerleştirilecek hazır objeler (Buildings, Drones, UI, VFX)
│   ├── Scenes/
│   │   ├── Boot.unity          # Yöneticilerin (Managers) yüklendiği başlangıç sahnesi
│   │   └── MainColony.unity    # Ana oyun ve gezegen sahnesi
│   ├── Scripts/
│   │   ├── Core/               # GameBootstrapper, ServiceLocator, EventBus, BigNumber, ObjectPool
│   │   ├── Economy/            # CurrencyManager, CostCalculator, ResourceInventory
│   │   ├── Buildings/          # BuildingBase, MiningStation, RefineryStation, LaunchpadStation
│   │   ├── Drones/             # DroneController, DroneStateMachine, DroneHub
│   │   ├── CameraInput/        # IsometricCameraController (Touch Pan & Pinch Zoom), TapBoostRaycaster
│   │   ├── Progression/        # ResearchManager, PrestigeWarpManager, QuestManager
│   │   ├── SaveSystem/         # SaveManager, GameSaveData, OfflineEarningsCalculator
│   │   ├── UI/                 # HUDView, UpgradePanelView, OfflinePopupView, WorldProgressBar
│   │   └── Feedback/           #AudioManager, FloatingTextSpawner, SquashStretchTween
│   └── Tests/
│       ├── EditMode/           # BigNumber, CostCalculator, OfflineEarnings birim testleri
│       └── PlayMode/           # Drone döngüsü ve UI entegrasyon testleri
└── ThirdParty/                 # İleride eklenecek hazır 3D/Ses paketleri
```

### 2.2 Sistemler Arası Bağımlılık Diyagramı

```mermaid
flowchart TD
    Boot["GameBootstrapper"] --> Save["SaveManager\n(JSON + Backup)"]
    Boot --> Econ["EconomyManager\n(BigNumber & Kaynaklar)"]
    Boot --> Offline["OfflineEarningsCalculator"]

    SO["ScriptableObject Configs\n(Bina, Drone, Gezegen Verileri)"] --> Stations["Üretim İstasyonları\n(Maden, Rafineri, Roket)"]
    SO --> Drones["Drone Filosu\n(State Machine)"]
    SO --> Prog["Progression\n(Tech Tree & Prestige)"]

    Stations -->|"Üretim / Satış"| Econ
    Drones -->|"Cevher Taşıma"| Stations
    Econ -->|"EventBus Bildirimi"| UI["uGUI Panelleri & HUD"]
    UI -->|"Satın Alma / Upgrade İsteği"| Econ
```

---

## 3. Idle Ekonomi Matematiği ve Denge Formülleri

Oyunumuzun oyuncuyu sıkmadan sürekli gelişim hissi vermesi için kanıtlanmış Idle Tycoon matematiğini kullanacağız:

1. **Seviye Yükseltme Maliyeti:**
   $$\text{Cost}(L) = \text{BaseCost} \times r^{(L - 1)}$$
   * Standart büyüme katsayısı: Madenler için $r = 1.15$, Rafineri için $r = 1.17$, Drone Hızı için $r = 1.14$.
2. **Toplu Satın Alma (`x1`, `x10`, `xMax`) Geometrik Seri Toplamı (Döngüsüz $O(1)$ Hesaplama):**
   $$\text{TotalCost}(L, n) = \text{Cost}(L) \times \frac{r^n - 1}{r - 1}$$
   * Oyuncunun mevcut parası $C$ ile alabileceği maksimum seviye adedi (`xMax`):
   $$n_{\max} = \left\lfloor \log_r \left( 1 + \frac{C \times (r - 1)}{\text{Cost}(L)} \right) \right\rfloor$$
3. **Eşik Çarpanları (Milestone Multipliers):**
   * Her bina **Seviye 10, 25, 50, 100, 150, 200** olduğunda üretim veya taşıma hızı anında **`x2`** katına çıkar. UI üzerindeki ilerleme çubuğu her zaman bir sonraki eşiğe (ör. `Lv. 18 / 25`) ne kadar kaldığını gösterir; bu oyuncuya sürekli "biraz daha oynayayım" hedefi verir.
4. **Darboğaz (Bottleneck) Çevrimdışı Kazanç Formülü:**
   * Oyuncu çevrimdışıyken saniye başına net üretim hızı ($\text{NetRate}$), hattın en yavaş halkası tarafından belirlenir:
   $$\text{EffectiveRate} = \min(\text{TotalMiningRate}, \text{TotalDroneHaulRate}, \text{RefineryProcessRate})$$
   $$\text{OfflineReward} = \text{EffectiveRate} \times \text{OreUnitValue} \times \min(\Delta t, t_{\max}) \times \eta_{\text{offline}}$$
   * Burada $t_{\max}$ varsayılan maksimum çevrimdışı süredir (ör. başlangıçta `4 saat`, araştırmalarla `12 saate` çıkar) ve $\eta_{\text{offline}} = 0.5$ (%50 temel verimlilik, yükseltmelerle %100'e çıkar).
5. **Prestige (Warp Çekirdeği) Formülü:**
   $$\text{EarnedCores} = \left\lfloor \left( \frac{\text{LifetimePlanetEarnings}}{\text{PrestigeThreshold}} \right)^{0.5} \right\rfloor$$
   * Her **1 Warp Çekirdeği**, tüm gezegenlerde kalıcı **+%10 gelir bonusu** sağlar.

---

## 4. Profesyonel GitHub Yapısı ve İş Akışı

Projeyi gerçek bir oyun stüdyosu disipliniyle yönetmek için aşağıdaki standartları kullanacağız:

### 4.1 Dal (Branch) ve Commit Stratejisi
* **`main`:** Her zaman hatasız derlenen, oynanabilir kararlı sürümler (`v0.1.0`, `v0.2.0` tag'leri buraya atılır).
* **`develop`:** Günlük geliştirmenin birleştiği ana entegrasyon dalı.
* **Özellik Dalları (`feat/<issue-no>-<kisa-ad>`):** Her GitHub Issue için ayrı dal açılır (Örn: `feat/7-drone-state-machine`, `fix/19-save-backup`). İş bitince Pull Request (PR) ile `develop` dalına birleştirilir.
* **Conventional Commits Standardı:**
  * `feat(drones): add autonomous harvest state machine (#7)`
  * `fix(save): prevent null reference on first boot (#19)`
  * `balance(economy): tune tier-1 extractor cost curve (#12)`
  * `docs(plan): mark M1 issues completed`

### 4.2 GitHub Etiketleri (Labels — `scripts/setup-github.ps1` ile Otomatik Kurulur)

| Etiket Adı | Renk | Açıklama |
| :--- | :--- | :--- |
| `type: architecture` | `#5319E7` | Temel sistemler, klasör yapısı, veri modelleri ve altyapı |
| `type: feature` | `#0E8A16` | Yeni oynanış mekaniği veya oyun özelliği |
| `type: economy-balance` | `#FBCA04` | Idle matematiği, maliyet eğrileri, üretim hızları ve denge |
| `type: ui-ux` | `#1D76DB` | Arayüz panelleri, HUD, dokunmatik kontroller ve kullanıcı deneyimi |
| `type: art-vfx` | `#D93F0B` | 3D Low-poly modeller, ışıklandırma, shader ve partikül efektleri |
| `type: audio` | `#C2E0C6` | Ses efektleri (SFX), müzik ve AudioMixer |
| `type: optimization` | `#006B75` | Mobil FPS, bellek (GC), Object Pooling ve pil optimizasyonu |
| `type: bug` | `#B60205` | Hata bildirimi ve düzeltmeler |
| `type: docs` | `#0075CA` | Dokümantasyon, GDD ve plan güncellemeleri |
| `priority: critical` | `#B60205` | Oyunun çalışmasını veya bir sonraki adımı doğrudan engelleyen iş |
| `priority: high` | `#D93F0B` | Mevcut Milestone'un tamamlanması için zorunlu iş |
| `priority: medium` | `#FBCA04` | Standart geliştirme görevi |
| `priority: low` | `#0E8A16` | Cila ve ekstra iyileştirme |
| `area: core-loop` | `#C5DEF5` | Maden -> Drone -> Rafineri -> Roket ana döngüsü |
| `area: persistence` | `#BFDADC` | Save/Load ve Offline kazanç sistemleri |
| `area: mobile` | `#FEF2C0` | Android/iOS ekran, dokunmatik ve build süreçleri |

---

## 5. Baştan Sona Milestone ve Issue Yol Haritası (`M0` – `M7`)

Aşağıdaki **8 Milestone** ve **34 Issue**, hem buradaki kontrol listemizde hem de `scripts/github-roadmap-data.json` üzerinden GitHub Issues sekmesinde birebir aynı numaralarla yer alır.

---

### M0: Repo, Altyapı ve Temel Mimari (`v0.1.0-setup`)
*Hedef: Git/GitHub bağlantısını, temiz klasör ağacını, büyük sayı sistemini ve mobil izometrik URP sahne temelini sıfır hatayla ayağa kaldırmak.*

- [ ] **Issue #1 — Git, Git LFS ve GitHub Repo Bağlantısının Kurulması** (`type: architecture`, `priority: critical`)
  - Unity `.gitignore` ve `.gitattributes` (Git LFS + UnityYAMLMerge) dosyalarının doğrulanması.
  - İlk temiz commit'in (`Initial commit`) atılması ve GitHub uzak deposuna bağlanması.
  - `scripts/setup-github.ps1` çalıştırılarak tüm Label, Milestone ve Issue'ların GitHub'a aktarılması.
- [x] **Issue #2 — Unity Klasör Ağacı (`Assets/_Game`), `.asmdef` ve Sahne Düzeni** (`type: architecture`, `priority: critical`)
  - `Assets/_Game/` alt klasörlerinin ve `AstroCore.Runtime.asmdef`, `AstroCore.Editor.asmdef`, `AstroCore.Tests.asmdef` dosyalarının oluşturulması.
  - `Boot.unity` ve `MainColony.unity` sahnelerinin Build Profiles listesine eklenmesi, hedef çözünürlüğün `1080x1920 Portrait` ayarlanması.
- [x] **Issue #3 — Çekirdek Altyapı: `BigNumber`, `EventBus` ve `GameBootstrapper`** (`type: architecture`, `priority: critical`)
  - Büyük sayıları (`1.50K`, `2.30M`, `1.10B`, `aa`, `ab`) hatasız hesaplayan ve formatlayan `BigNumber` struct'ı + EditMode birim testleri.
  - Sistemlerin gevşek bağlı (decoupled) konuşması için merkezi `EventBus` yapısının yazılması.
- [x] **Issue #4 — 3D İzometrik Kamera, Gezegen Zemini ve URP Görsel Tabanı** (`type: art-vfx`, `priority: high`)
  - Sanat İncili (Art Bible) renk paletinin (`PaletteSO`) belirlenmesi (Uzay laciverti gölge, kızıl-turuncu gezegen toprağı, camgöbeği enerji kristalleri).
  - Orthographic İzometrik kamera açısının (`Rotation: 35, 45, 0`), yönlü güneş ışığının ve mobil dostu URP Volume (Tonemapping + hafif Bloom) ayarlarının yapılması.

---

### M1: Çekirdek Üretim ve Otonom Drone Döngüsü — Greybox (`v0.2.0-core-loop`)
*Hedef: Henüz 3D model aramadan, renkli geometrik bloklarla (Greybox) Maden -> Drone -> Rafineri -> Kargo Roketi -> Para kazanma döngüsünü uçtan uca oynanabilir yapmak.*

- [ ] **Issue #5 — Veri Katmanı: Kaynak, Bina ve Drone `ScriptableObject` Şemaları** (`type: architecture`, `area: core-loop`, `priority: critical`)
  - `ResourceDefinitionSO`, `BuildingConfigSO` ve `DroneConfigSO` sınıflarının yazılması ve ilk test verilerinin (`Demir Kristali`, `Maden Kuyusu Mk1`, `Rafineri`, `Kargo Rampası`) oluşturulması.
- [ ] **Issue #6 — Maden Kuyusu (`MiningStation`) Üretim ve Depo Sistemi** (`type: feature`, `area: core-loop`, `priority: critical`)
  - Zamanlayıcı tabanlı cevher çıkarma, maksimum iç depo sınırı (depo dolunca üretimin durması — drone taşımasının önemini hissettirmek için) ve cevher teslim alma API'si.
- [ ] **Issue #7 — Otonom Drone State Machine ve Hareket Sistemi** (`type: feature`, `area: core-loop`, `priority: critical`)
  - `DroneController` durum makinesi: `IdleAtHub` → `FlyToMine` → `Harvesting` → `FlyToRefinery` → `Unloading` → tekrar döngü.
  - İskelet animasyonu gerektirmeyen akıcı süzülme (hover sinüs dalgası) ve hareket yönüne doğru hafif öne eğilme (pitch/bank tilt) fiziği.
- [ ] **Issue #8 — Rafineri (`RefineryStation`) Cevher İşleme Hattı** (`type: feature`, `area: core-loop`, `priority: high`)
  - Drone'ların bıraktığı ham cevheri alıp belirli sürede yüksek değerli işlenmiş enerji külçesine dönüştüren kuyruk ve çıkış deposu sistemi.
- [ ] **Issue #9 — Kargo Roketi (`LaunchpadStation`) İhracat ve Satış Döngüsü** (`type: feature`, `area: core-loop`, `priority: high`)
  - Rafineriden gelen işlenmiş ürünleri yükleyen, kapasitesi dolunca (veya periyodik zamanlayıcıyla) yörüngeye yükselip `EconomyManager`'a toplu Galaktik Kredi kazandıran roket döngüsü.

---

### M2: Ekonomi, Yükseltme (Upgrade) ve Darboğaz Matematiği (`v0.3.0-economy`)
*Hedef: Kazanılan parayı harcayıp koloniyi büyütme hissini, toplu satın alma matematiğini ve yeni kuyu/drone kilit açmalarını devreye almak.*

- [ ] **Issue #10 — `EconomyManager` ve Gerçek Zamanlı Üretim Hızı (`/sn`) Takibi** (`type: economy-balance`, `priority: critical`)
  - Galaktik Kredi, Bilim Puanı ve Warp Çekirdeği bakiyelerinin yönetimi; son 5 saniyelik hareketli ortalamayla gerçek `/sn` kazanç hesabı.
- [ ] **Issue #11 — Geometrik Seri `CostCalculator` (`x1`, `x10`, `xMax`) ve Birim Testleri** (`type: economy-balance`, `priority: high`)
  - Üstel maliyet formülünün ve `x1 / x10 / xMax` satın alma hesaplayıcısının yazılması; EditMode testleriyle doğrulanması.
- [ ] **Issue #12 — Bina Seviye Yükseltme ve Milestone Çarpan Eşikleri (`Lv.10/25/50/100`)** (`type: economy-balance`, `priority: high`)
  - Maden, Rafineri ve Roket istasyonlarının seviye atladıkça hız/kapasite artışı ve eşik seviyelerde `x2` sıçrama mekaniği.
- [ ] **Issue #13 — Yeni Maden Damarı ve Yeni Drone Slotu Kilit Açma (`Unlock`) Sistemi** (`type: feature`, `area: core-loop`, `priority: medium`)
  - Haritada kilitli duran 2., 3. ve 4. maden sahalarının kredi ödenerek inşaat alanından aktif madene dönüşmesi ve Drone Hub'a yeni drone eklenmesi.

---

### M3: Mobil UI / HUD ve Dokunmatik Kontroller (`v0.4.0-ui-ux`)
*Hedef: Oyunu fare veya mobilde tek başparmakla rahatça oynanabilir, okunaklı ve tepkisel bir arayüze kavuşturmak.*

- [ ] **Issue #14 — Mobil Dokunmatik Kamera (`Pan` + `Pinch-to-Zoom`) ve Bina Seçimi** (`type: ui-ux`, `area: mobile`, `priority: critical`)
  - Unity `InputSystem` ile hem PC fare hem mobil dokunmatik uyumlu harita kaydırma, sınırlandırma (clamp), yakınlaştırma ve UI açıkken tıklama çakışmasını engelleme (`EventSystem` kontrolü).
- [ ] **Issue #15 — Üst HUD Barı (`Safe Area`, Kredi, `/sn` Üretim, Warp Çekirdeği)** (`type: ui-ux`, `area: mobile`, `priority: high`)
  - Çentikli (notch) telefon ekranlarına tam uyumlu `SafeAreaFitter` bileşeni ve üst bilgi barı.
- [ ] **Issue #16 — Bina Detay & Yükseltme Alt Çekmecesi (`Upgrade Bottom Sheet`) ve `x1/x10/xMax` Seçici** (`type: ui-ux`, `priority: high`)
  - Bir binaya tıklandığında alttan kayarak açılan yükseltme kartı: mevcut üretim, sonraki seviye artışı, bir sonraki `x2` eşiğine ilerleme çubuğu ve satın alma butonu.
- [ ] **Issue #17 — 3D Dünya Üstü (`World-Space`) İlerleme ve Doluluk Çubukları** (`type: ui-ux`, `priority: medium`)
  - Madenlerin ve roketin üzerinde kameraya bakan (`Billboard`) minimalist doluluk/üretim halkaları ve "Depo Dolu!" uyarısı.
- [ ] **Issue #18 — Dokunmatik Hızlandırma (`Tap-to-Boost` Overcharge) Mekaniği** (`type: feature`, `area: mobile`, `priority: medium`)
  - Oyuncu aktif oynarken madenlere veya rafineriye dokunduğunda birkaç saniyeliğine `x2` üretim hızı veren aktif etkileşim katmanı.

---

### M4: Kayıt Sistemi, Çevrimdışı Kazanç ve Kalıcılık (`v0.5.0-persistence`)
*Hedef: Gerçek bir Idle oyununun kalbi olan "oyunu kapatıp saatler sonra açınca koloni çalışmaya devam etmiş" hissini güvenli şekilde kurmak.*

- [ ] **Issue #19 — Sürüm Destekli JSON `SaveManager` ve Yedekli (`Backup`) Kayıt** (`type: architecture`, `area: persistence`, `priority: critical`)
  - Tüm bina seviyeleri, açık slotlar, kaynaklar ve zaman damgasını `Application.persistentDataPath` altına atomik olarak yazan (`save.json` + `save.bak`) sistem; `OnApplicationPause` ve 30 saniyelik periyodik otomatik kayıt.
- [ ] **Issue #20 — Darboğaz Tabanlı `OfflineEarningsCalculator` Motoru** (`type: economy-balance`, `area: persistence`, `priority: critical`)
  - Son çıkış ile giriş arasındaki süreyi hesaplayıp maden/drone/rafineri darboğazına göre çevrimdışı kazancı üreten matematik modülü + birim testleri.
- [ ] **Issue #21 — "Hoş Geldin Komutan" Çevrimdışı Kazanç Özet Penceresi (`Offline Popup`)** (`type: ui-ux`, `area: persistence`, `priority: high`)
  - Oyuna dönüldüğünde dışarıda geçen süreyi, kazanılan krediyi ve "Topla" (veya ileride "2x Topla") butonunu gösteren şık karşılama ekranı.
- [ ] **Issue #22 — Geliştirici Hata Ayıklama (`Debug / Cheat`) Paneli** (`type: architecture`, `priority: low`)
  - Sadece geliştirme modunda (`UNITY_EDITOR || DEVELOPMENT_BUILD`) çalışan `+10K Kredi`, `+1 Saat Offline Simüle Et`, `Kaydı Sıfırla`, `Oyun Hızı x5` test araçları.

---

### M5: İlerleme, Araştırma Ağacı ve Gezegen Prestige Sistemi (`v0.6.0-progression`)
*Hedef: Oyunun 15 dakikalık bir demodan günlerce oynanacak derinlikte bir mobil oyuna dönüşmesi.*

- [ ] **Issue #23 — Bilim Laboratuvarı ve Kalıcı Araştırma Ağacı (`Tech Tree`)** (`type: feature`, `priority: high`)
  - Drone uçuş hızı, çevrimdışı süre sınırı, roket yakıt verimliliği ve maden satış değeri gibi kalıcı yükseltmelerin yapıldığı Araştırma sekmesi.
- [ ] **Issue #24 — Koloni Değerlemesi ve Gezegenler Arası Göç (`Warp Jump` Prestige)** (`type: feature`, `economy-balance`, `priority: critical`)
  - Koloni değerini hesaplama, kazanılacak `Warp Çekirdeği` önizlemesi, sıfırlama ve kalıcı çarpanla yeni gezegene geçiş akışı.
- [ ] **Issue #25 — Çoklu Gezegen Profilleri (Kızıl Çöl, Buzul Uydu, Volkanik Kuşak)** (`type: art-vfx`, `type: feature`, `priority: medium`)
  - Her gezegenin kendine özgü renk paleti (`PlanetConfigSO`), özel cevher türleri ve daha yüksek gelir çarpanlarıyla yüklenmesi.
- [ ] **Issue #26 — Görev ve Başarım Sistemi (`Milestones & Quests`)** (`type: feature`, `type: ui-ux`, `priority: medium`)
  - Ekranın üst/yan kısmında oyuncuya bir sonraki adımı gösteren mikro hedefler (*"İlk Drone'unu Seviye 5 yap"*, *"2. Maden Kuyusunu Aç"*, *"İlk Kargo Roketini Fırlat"*) ve ödülleri.

---

### M6: 3D Low-Poly Görselleştirme, Ses ve "Juice" Hissiyatı (`v0.7.0-polish`)
*Hedef: Gri kutuları (Greybox) çıkarıp oyunu görsel ve işitsel olarak profesyonel, tatmin edici bir mobil oyuna dönüştürmek.*

- [ ] **Issue #27 — 3D Low-Poly Binalar, Drone Modelleri ve Gezegen Çevre Düzeni** (`type: art-vfx`, `priority: high`)
  - Maden kulesi, rafineri fırını, kargo roketi, drone modelleri ve gezegen kayaları/kristallerinin sahneye ve prefab'lara entegrasyonu.
- [ ] **Issue #28 — Görsel Efektler (`VFX`): Drone Kazım Lazeri, İtici İzleri ve Roket Kalkış Dumanı** (`type: art-vfx`, `priority: high`)
  - Drone cevher kazarken çıkan lazer ışını + kıvılcım partikülleri, arkadaki `TrailRenderer` izi ve roket kalkışında alev/duman efekti.
- [ ] **Issue #29 — Oyun Hissiyatı (`Game Feel / Juice`): Yaylanma Animasyonları ve Uçan Sayılar** (`type: ui-ux`, `type: art-vfx`, `priority: medium`)
  - Bina seviye atladığında "pıt" diye büyüyüp küçülme (`Squash & Stretch`), para kazanıldığında yükselen `+1.2K` yazıları ve roket kalkarken hafif kamera sarsıntısı + mobil titreşim (`Haptics`).
- [ ] **Issue #30 — Ses Yöneticisi (`AudioMixer`), Uzay Ambiyansı ve Etkileşim Sesleri (`SFX`)** (`type: audio`, `priority: medium`)
  - `MusicVol` ve `SFXVol` ayarlarına sahip `AudioMixer`, dinlendirici bilim kurgu arka plan müziği, buton/upgrade/lazer/roket sesleri ve Ayarlar penceresi.

---

### M7: Mobil Optimizasyon, Gelir Modeli ve Mağaza Çıkışı (`v1.0.0-release`)
*Hedef: Telefonu ısıtmayan, sabit 60 FPS çalışan, rehberi (tutorial) ve mağaza paketi hazır tam sürüm.*

- [ ] **Issue #31 — Mobil Performans, `Object Pooling` ve Pil Tasarrufu Optimizasyonu** (`type: optimization`, `area: mobile`, `priority: high`)
  - Uçan yazılar, partiküller ve taşınan cevher paketleri için `ObjectPool` kullanımı (sıfır çöp bellek / GC spike); URP Batcher doğrulaması ve 30/60 FPS pil tasarrufu modu.
- [ ] **Issue #32 — İlk 3 Dakika Etkileşimli Oyuncu Rehberi (`Onboarding Tutorial`)** (`type: ui-ux`, `priority: high`)
  - Oyunu ilk kez açan oyuncuya ilk madeni kurduran, ilk drone'u çalıştıran ve ilk yükseltmeyi yaptıran sade, sıkmayan ok/vurgu rehberi.
- [ ] **Issue #33 — Opsiyonel Mobil Gelir Altyapısı (Ödüllü Reklam Kancaları & Mağaza)** (`type: feature`, `area: mobile`, `priority: low`)
  - Oyuncuyu zorlamayan ödüllü reklam noktalarının (`Offline Kazancı 2x Yap`, `15 Dakika 2x Üretim Hızı`) arayüz ve servis (`IAdService` soyutlaması / LevelPlay hazır mimari) entegrasyonu.
- [ ] **Issue #34 — Android Build (`APK` / `AAB`), Uygulama İkonu ve `v1.0.0` Çıkış Paketi** (`type: architecture`, `area: mobile`, `priority: critical`)
  - Uygulama ikonu, açılış ekranı (Splash), IL2CPP + ARM64 Android ayarları, gerçek cihaz / emülatör testi ve `v1.0.0` sürüm etiketinin oluşturulması.

---

## 6. Her Geliştirme Oturumunda Çalışma Rutinimiz ("Sıfır Unutma" Protokolü)

Birlikte çalışırken hiçbir detayı atlamamak için her adımı şu 5 basamakla yürüteceğiz:

1. **Hedef Seçimi:** Bu dosyadaki sıradaki açık Issue'yu (Örn: `Issue #2`) açıp kapsamını netleştiririz ve `feat/2-folder-structure` dalına geçeriz.
2. **Adım Adım Uygulama & Öğrenme:** İlk büyük projen olduğu için yazdığımız her yeni sistemi *neden öyle kurduğumuzu* kısa ve anlaşılır şekilde açıklayarak kodlar ve sahneye bağlarız.
3. **Doğrulama (Konsol & Test):** Unity konsolunda **0 hata** olduğunu, birim testlerinin geçtiğini ve Play modunda beklendiği gibi çalıştığını doğrularız.
4. **Plan Güncellemesi:** Buradaki ilgili Issue kutucuğunu `[x]` olarak işaretleriz.
5. **Commit & Push:** Değişiklikleri `.meta` dosyalarıyla birlikte anlamlı bir commit mesajıyla GitHub'a gönderip ilgili GitHub Issue'sunu kapatırız.
