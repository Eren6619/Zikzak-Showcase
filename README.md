# Zikzak

<p align="center">
  <a href="#english">English</a> • <a href="#türkçe">Türkçe</a>
</p>

https://github.com/user-attachments/assets/9631c078-bece-42ee-b4e5-67a1254921c2

<p align="center">
  <img src="Screenshots/screenshot.png" alt="Zikzak Screenshot 1" width="190" />
  <img src="Screenshots/screenshot2.png" alt="Zikzak Screenshot 2" width="190" />
  <img src="Screenshots/screenshot3.png" alt="Zikzak Screenshot 3" width="190" />
  <img src="Screenshots/screenshot4.png" alt="Zikzak Screenshot 4" width="190" />
</p>

<p align="center">
  <img src="Screenshots/screenshot5.png" alt="Zikzak Screenshot 5" width="190" />
  <img src="Screenshots/screenshot6.png" alt="Zikzak Screenshot 6" width="190" />
  <img src="Screenshots/screenshot7.png" alt="Zikzak Screenshot 7" width="190" />
  <img src="Screenshots/screenshot8.png" alt="Zikzak Screenshot 8" width="190" />
</p>

---

## English

A 2D turn-based puzzle-platformer with a handcrafted paper and origami visual style, built with **Unity 6 (URP 2D)** for **Android & iOS**.

> **Note:** This is a public **showcase repository** for a pre-release title. The full Unity project and commercial assets remain in a private repository. Below you can explore gameplay visuals, system architecture, and selected C# code samples.

### Overview

In **Zikzak**, every move counts. Instead of standard one-way swipes, players control the character through a signature **swipe-and-pullback** gesture system—chaining turns fluidly across traps, enemies, and multi-stage boss fights set inside a folding storybook world.

### Key Features
* **Custom Turn-Based Engine (`TurnEngine`):** Deterministic turn sequencing synchronizing player actions, environmental hazards, and enemy/boss states.
* **Signature Gesture Controls:** Swipe-and-pullback movement, uninterrupted move chaining, double-tap attacks, hold-to-guard, and circle-drawing detection for special abilities.
* **6 Realms & 96 Handcrafted Levels:** 6 themed adventure worlds (16 levels each) verified for solvability and pacing with a custom **Python level solver**.
* **6 Playable Characters:** Distinct paper-crafted characters with unique abilities and interactive character selection.
* **Procedural Boss Battles:** Multi-phase encounters including the **Kite Dragon** and **Sand Worm**, built with procedural polygon visuals and custom physics.
* **Code-Driven Origami UI & Cutscenes:** Zero-prefab procedural UI elements, 9-strip paper-fold screen transitions, and book-style page-turning story cutscenes.

### Tech Stack

| Category | Technologies |
| :--- | :--- |
| **Engine & Rendering** | Unity 6, Universal Render Pipeline (URP 2D) |
| **Programming** | C#, Unity Input System |
| **Tools & Validation** | Python (Custom Level Solver) |
| **Target Platforms** | Android, iOS |

### Selected Code Samples

Cleaned architectural excerpts from the project are available in the [`SampleCode/`](SampleCode) directory:

* **[`GestureInput.cs`](SampleCode/GestureInput.cs)** — Event-driven input controller supporting both touch gestures (Unity Input System `Pointer`) and keyboard fallback. Implements a 3-phase swipe state machine (`Idle → Swiping → Chaining`), resolution-scaled thresholds, and geometric circle recognition using sweep angle and polygon area fill ratio.
* **[`KiteDragonView.cs`](SampleCode/KiteDragonView.cs)** — Procedural origami boss view constructed via polygon meshes (`PaperShape`). Features lightweight Verlet-style distance constraints for the 11-segment wind-reactive tail, dynamic `LineRenderer` kite string, and callback-driven dive/crash coroutines decoupled from combat state.
* **[`PaperTransition.cs`](SampleCode/PaperTransition.cs)** — Code-generated 9-strip folding paper screen transition running on `Time.unscaledTime` (safe while paused), supporting layered title typography and `onCovered` / `onComplete` lifecycle hooks.

### Role
**Solo Developer** — Game Design, Gameplay Programming, System Architecture, Level Design & Validation, Procedural UI & Visual Direction.

---

## Türkçe

**Unity 6 (URP 2D)** ile **Android ve iOS** için geliştirilen, kâğıt ve origami görsel stiline sahip 2D sıra tabanlı bulmaca-platform oyunu.

> **Not:** Bu depo, henüz yayınlanmamış ticari projenin herkese açık **vitrin (showcase)** sürümüdür. Tam Unity projesi ve görsel/ses varlıkları gizli depoda tutulmaktadır. Aşağıda oynanış görüntülerini, sistem mimarisini ve seçilmiş C# kod örneklerini inceleyebilirsiniz.

### Genel Bakış

**Zikzak**'ta her hamle önemlidir. Standart tek yönlü kaydırma yerine oyuncular karakteri özgün **ileri kaydır–geri çek** hareket sistemiyle yönetir; katlanan bir hikâye kitabının içinde tuzaklar, düşmanlar ve çok aşamalı boss savaşları boyunca hamlelerini kesintisiz biçimde zincirler.

### Öne Çıkan Özellikler
* **Özel Sıra Tabanlı Motor (`TurnEngine`):** Oyuncu hamlelerini, çevre tuzaklarını ve düşman/boss durumlarını deterministik biçimde senkronize eden yapı.
* **Özgün Dokunmatik Hareket Sistemi:** İleri kaydır–geri çek hareketi, parmak kaldırmadan hamle zincirleme, çift dokunmayla saldırı, basılı tutarak savunma ve daire çizerek özel yetenek tetikleme.
* **6 Diyar & 96 Bölüm:** Her biri 16 bölümden oluşan 6 tematik dünya; tüm bölümlerin çözülebilirliği özel bir **Python bölüm çözücü** ile doğrulanmıştır.
* **6 Oynanabilir Karakter:** Kendine özgü yeteneklere sahip kâğıt tasarım karakterler ve etkileşimli karakter seçimi.
* **Prosedürel Boss Savaşları:** **Uçurtma Ejder** ve **Kum Solucanı** dâhil çok aşamalı boss karşılaşmaları; kodla üretilen çokgen (polygon) görseller ve özel fizik hesaplamaları.
* **Kodla Üretilen Origami Arayüz & Sinematikler:** Prefab bağımlılığı olmadan kodla oluşturulan UI bileşenleri, 9 şeritli kâğıt katlama sahne geçişleri ve kitap sayfası çevirme animasyonlu hikâye sahneleri.

### Kullanılan Teknolojiler

| Kategori | Teknolojiler |
| :--- | :--- |
| **Oyun Motoru & Grafik** | Unity 6, Universal Render Pipeline (URP 2D) |
| **Programlama** | C#, Unity Input System |
| **Araçlar & Doğrulama** | Python (Özel Bölüm Çözücü) |
| **Hedef Platformlar** | Android, iOS |

### Seçilmiş Kod Örnekleri

Projeden temizlenmiş mimari kod örneklerine [`SampleCode/`](SampleCode) klasöründen ulaşabilirsiniz:

* **[`GestureInput.cs`](SampleCode/GestureInput.cs)** — Hem dokunmatik hareketleri (Unity Input System `Pointer`) hem klavye kontrollerini destekleyen event tabanlı girdi yöneticisi. 3 aşamalı kaydırma durum makinesi (`Idle → Swiping → Chaining`), ekran çözünürlüğüne uyarlanan dinamik eşik ve tarama açısı/alan oranı kullanan geometrik daire algılama içerir.
* **[`KiteDragonView.cs`](SampleCode/KiteDragonView.cs)** — Çokgen mesh'lerle (`PaperShape`) kod üzerinden oluşturulan prosedürel origami boss görünümü. 11 boğumlu rüzgâra duyarlı kuyruk için hafif Verlet benzeri mesafe kısıtı, dinamik `LineRenderer` uçurtma ipi ve savaş mantığından ayrık callback tabanlı dalış/düşüş coroutine'leri barındırır.
* **[`PaperTransition.cs`](SampleCode/PaperTransition.cs)** — Oyun duraklatılmışken bile çalışan (`Time.unscaledTime`), kodla üretilmiş 9 şeritli kâğıt katlama ekran geçişi; katmanlı başlık tipografisi ve `onCovered` / `onComplete` yaşam döngüsü kancalarını destekler.

### Rol
**Solo Geliştirici** — Oyun Tasarımı, Oynanış Programlama, Sistem Mimarisi, Bölüm Tasarımı ve Doğrulama, Prosedürel Arayüz ve Görsel Yönetim.

---

## Contact / İletişim

* **LinkedIn:** [linkedin.com/in/erensari-dev](https://www.linkedin.com/in/erensari-dev/)
* **GitHub:** [github.com/Eren6619](https://github.com/Eren6619)