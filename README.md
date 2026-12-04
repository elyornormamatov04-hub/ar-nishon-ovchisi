# AR Nishon Ovchisi (AR Target Hunter)

Kengaytirilgan reallik (AR) asosidagi mobil o‘yin. Bu «Virtual va kengaytirilgan reallik (VR/AR)» fanidan 2-amaliy topshiriq.

Telefon kamerasi haqiqiy pol yoki stolni aniqlaydi, o‘yinchi unga 3D o‘yin maydonini joylashtiradi. Maydonda yuruvchi jonzotlar, qal’alar, dronlar, nishonlar va bonuslar paydo bo‘ladi. O‘yinchi ekranga tegib yoki telefonni harakatlantirib nishonga oladi, ball to‘playdi va 3 ta darajadan o‘tadi.

Loyiha ikki qismdan iborat va ikkalasi bir xil o‘yin dizaynida ishlaydi:

| Qism | Texnologiya | Qayerda ishlaydi |
|---|---|---|
| **Android ilova (APK)** | Unity 2022.3, C#, AR Foundation 5.1, Google ARCore | ARCore qo‘llab-quvvatlaydigan Android telefon |
| **Web-sayt va WebAR o‘yin** | three.js r187, WebXR (immersive-ar, hit-test, DOM overlay), Web Audio | Android’da Chrome: haqiqiy AR. Boshqa qurilmalarda: 3D rejim |

## Papkalar tuzilishi

```
AR_NISHON_OVCHISI/
├── README.md        ← shu qo‘llanma
├── index.html       ← GitHub Pages uchun: saytga yo‘naltiradi
├── web/             ← web-sayt (index.html) va WebAR o‘yin (play.html)
├── android/         ← Unity loyihasi (Android APK manbasi)
├── source/          ← barcha kodlar nusxasi (o‘qish uchun)
├── build/           ← tayyor APK shu yerga qo‘yiladi
├── screenshots/     ← skrinshotlar
└── report/          ← Word hisobot va video ssenariy
```

---

## 1. Web-versiyani ishga tushirish

### a) Internetda: GitHub Pages (tavsiya etiladi)
1. Loyihani GitHub’ga yuklang (2-bo‘lim).
2. Ombor sahifasida **Settings → Pages** ni oching.
3. **Source:** `Deploy from a branch`, **Branch:** `main`, papka **/(root)** ni tanlab, **Save** ni bosing.
4. 1–2 daqiqadan keyin sayt shu manzilda ochiladi:
   `https://elyornormamatov04-hub.github.io/ar-nishon-ovchisi/`

WebXR faqat **HTTPS** orqali ishlaydi, GitHub Pages esa HTTPS beradi. Shuning uchun saytni telefonda ochib, haqiqiy AR’da o‘ynash mumkin.

### b) Kompyuterda (sinash uchun)
```bash
cd AR_NISHON_OVCHISI
python -m http.server 8000
```
So‘ng brauzerda `http://localhost:8000/web/` ni oching. Kompyuterda o‘yin 3D rejimda ishlaydi: sichqoncha bilan teging, sudrab aylantiring, g‘ildirak bilan yaqinlashtiring.
`index.html` faylini ikki marta bosib ochish ishlamaydi: brauzer xavfsizlik sababli modullarni yuklamaydi, server kerak.

### WebAR’da qanday o‘ynaladi
- **Android + Chrome + ARCore:** «Brauzerda o‘ynash» → darajani tanlang → kamera ruxsatini bering → polni skanerlang → yashil halqa chiqqach ekranga teging → **BOSHLASH**.
- **iPhone yoki kompyuter:** WebXR AR qo‘llab-quvvatlanmaydi, shuning uchun o‘yin 3D rejimda ochiladi. Sozlamalarda «TELEFON HARAKATI» tanlansa, telefonda kamera giroskop bilan buriladi.

---

## 2. GitHub’ga yuklash
1. github.com → **+ → New repository** → nomi `ar-nishon-ovchisi`, **Public**, README qo‘shmang → **Create repository**.
2. «uploading an existing file» havolasini bosing.
3. GitHub bir martada ko‘pi bilan 100 ta fayl qabul qiladi, loyihada esa ~107 ta fayl bor. Shuning uchun ikki marta yuklang:
   - **1-marta:** `AR_NISHON_OVCHISI` papkasi ichidan `source` papkasidan **boshqa hammasini** belgilab brauzerga sudrang → **Commit changes**.
   - **2-marta:** omborda **Add file → Upload files** → `source` papkasini sudrang → **Commit changes**.
4. Veb-sayt uchun: **Settings → Pages → Branch: `main`, papka: `/ (root)` → Save**. 1–3 daqiqadan keyin sayt manzili: `https://<login>.github.io/ar-nishon-ovchisi/`

---

## 3. Android APK: Unity Build Automation (kompyuterga Unity o‘rnatmasdan)
1. **cloud.unity.com** → **Projects → Create project** → `AR Nishon Ovchisi`.
2. **DevOps → Build Automation → Settings → Source control:** turini **GitHub** qilib, **Authorize** (yoki Personal Access Token) bosing, so‘ng `ar-nishon-ovchisi` omborini tanlang → **Save**.
3. **Configurations → Add new** (to‘liq Target setup):
   - Platform: **Android**, Branch: **main**
   - **Project subfolder: `android`** (muhim)
   - Unity version: **Unity 2022.3.62f3**, Builder: **Windows**, Machine: **Windows Micro (free tier)**
   - Credentials: Bundle ID **`com.artargethunter.game`**, Credentials set: mavjud yoki yangi debug to‘plam
   - Advanced → Script hooks → **Pre-Export Method: `CloudBuildHooks.PreExport`**
4. **Save** → **Build**. Yig‘ish 20–40 daqiqa davom etadi. **Success** bo‘lgach, APK’ni yuklab oling.
5. APK’ni `build/AR_Nishon_Ovchisi.apk` nomi bilan saqlang.
6. Saytdagi «Android APK» tugmasi ishlashi uchun: GitHub omboringizda **Releases → Create a new release** → Tag: `v1.0` → faylni `AR_Nishon_Ovchisi.apk` nomi bilan yuklang → **Publish release**.

Unity o‘rnatilgan kompyuterda esa: Unity Hub → `android` papkasini ochish → *Set up now* → menyu **AR Nishon Ovchisi › 2. Build Android APK**.

## 4. Telefonga o‘rnatish
APK’ni telefonga o‘tkazing (Telegram, USB yoki Google Drive orqali) → ochib **Install** ni bosing. «Noma’lum manbalar»ga ruxsat bering. Ilovani ochib, kamera ruxsatini bering.

---

## 5. Topshiriq talablarining bajarilishi
| Talab | Android (Unity) | Web (WebXR) |
|---|---|---|
| Kamera va real muhit tasviri | ARCameraBackground | WebXR immersive-ar |
| Gorizontal sirtni aniqlash | ARPlaneManager (Horizontal) | WebXR hit-test |
| O‘yin maydonini joylashtirish | Raycast + teginish / JOYLASHTIRISH | Hit-test halqasi + teginish |
| Bosh menyu, darajalar, sozlamalar | ✓ (o‘zbekcha) | ✓ (o‘zbekcha) |
| 3D personaj, to‘siq, nishon (≥5 xil) | jonzot, zirhli jonzot, dron, nishon, quti, taxta, devor, bomba, tanga, yurak, kristall | xuddi shunday |
| Teginish orqali boshqarish | ✓ | ✓ |
| Telefon harakati orqali boshqarish | AR kamera + «Telefon harakati» mo‘ljal rejimi | AR kamera + mo‘ljal rejimi, 3D’da giroskop |
| 3 ta daraja, murakkablik oshadi | 60 / 75 / 90 s | 60 / 75 / 90 s |
| Ball, vaqt, hayot | ✓ | ✓ |
| Collision (to‘qnashuv) | SphereCast + Rigidbody fizika | segment-sfera to‘qnashuvi + soddalashtirilgan fizika |
| Animatsiya, ovoz | ✓ (sintez qilingan ovozlar) | ✓ (Web Audio) |
| Natijalar oynasi, qayta boshlash | ✓ (HUD’da QAYTA tugmasi) | ✓ |
| Skrinshot saqlash | Galereya (Pictures/AR Nishon Ovchisi) | PNG fayl (Yuklanmalar) |
| Qo‘shimcha: reyting, yulduzlar, kombo | ✓ | ✓ |

## 6. Sinov holati
- **Web-versiya** Chromium brauzerida avtomatik sinovdan o‘tdi (3D rejimda). Tekshirilganlar: menyu va barcha ekranlar, 3 ta daraja, otish va to‘qnashuv, ball, kombo, vaqt, hayot, dubulg‘ali jonzot (2 marta tegish), qal’a qulashi va jonzotning yiqilishi, dronlar, bomba, pauza, davom etish, qayta boshlash, g‘alaba, mag‘lubiyat, reyting va surat yuklab olish. JavaScript xatosi bo‘lmadi.
- **WebXR AR rejimi** (kamera va hit-test) faqat ARCore’li telefonda ishlaydi, uni o‘sha yerda tekshirish kerak.
- **Android APK** Unity Build Automation’da yig‘iladi va telefonda tekshiriladi (3-bo‘lim). Kod kechagi telefonda ishlagan loyiha asosida yozilgan va statik tekshiruvdan xatosiz o‘tgan. Lekin yangi kod hali kompilyatsiya qilinmagan, shuning uchun birinchi yig‘ishda xato chiqsa, log’ni tekshiring.

## 7. Muammolar va yechimlar
| Muammo | Yechim |
|---|---|
| Saytda AR tugmasi bosilganda 3D rejim ochiladi | Telefon ARCore’ni qo‘llamaydi yoki brauzer Chrome emas. Sayt HTTPS’da ochilganini tekshiring. |
| Sirt topilmayapti | Yorug‘ joyda, naqshli sirtda telefonni sekin harakatlantiring. |
| Unity yig‘ish xato bilan tugadi | Build log’dagi qizil `error CS…` qatorlarini tekshiring. Project subfolder `android` ekanini tekshiring. |
| Saytdagi APK tugmasi 404 beradi | GitHub Releases’ga `AR_Nishon_Ovchisi.apk` faylini yuklang (3-bo‘lim, 6-qadam). |
