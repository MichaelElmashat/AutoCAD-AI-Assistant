<p align="center">
  <img src="docs/assets/banner.svg" alt="CAD AI Studio Pro — مساعد أوتوكاد بالذكاء الاصطناعي" width="100%">
</p>

<p align="center">
  <a href="https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/actions/workflows/build.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/MichaelElmashat/AutoCAD-AI-Assistant/build.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI%20Build" alt="CI Build">
  </a>
  <a href="https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/releases">
    <img src="https://img.shields.io/github/v/release/MichaelElmashat/AutoCAD-AI-Assistant?include_prereleases&style=for-the-badge&logo=autodesk&logoColor=white&color=2563EB&label=Release" alt="Latest Release">
  </a>
  <img src="https://img.shields.io/badge/AutoCAD%20%2F%20Civil%203D-2020%E2%80%932026%2B-38BDF8?style=for-the-badge&logo=autodesk&logoColor=white" alt="AutoCAD Compatibility">
  <img src="https://img.shields.io/badge/.NET-4.7.2%20%26%208.0-4F46E5?style=for-the-badge&logo=dotnet&logoColor=white" alt="Dual Target .NET">
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-10B981?style=for-the-badge" alt="MIT License">
  </a>
</p>

<p align="center">
  <strong>🌐 اللغة:</strong>
  &nbsp;🇺🇸 <a href="README.md"><strong>English</strong></a>
  &nbsp;|&nbsp;
  🇪🇬 <strong>العربية</strong>
</p>

---

<div dir="rtl">

**CAD AI Studio Pro** (`CadAiAssistant`) هي إضافة هندسية احترافية مدمجة (**Dockable WPF Studio Palette**) لبرنامج **Autodesk AutoCAD & Civil 3D (2020 – 2026+)** من تطوير **المهندس مايكل المشاط (Eng. Michael Elmashat)**، تتيح للمهندسين والمكاتب الاستشارية التصميم والرسم بالذكاء الاصطناعي بالعربية والإنجليزية عبر **OpenRouter (موديلات مجانية)** أو **Google Gemini** أو **OpenAI** مباشرة داخل مساحة عمل أوتوكاد.

---

## 💻 توافق الإصدارات (Dual-Architecture Universal Bundle)

تم بناء الحزمة بمعمارية مزدوجة داخل نفس ملف التعريف (`PackageContents.xml`) ليختار أوتوكاد المكتبة المتوافقة معه تلقائياً:

| إصدار AutoCAD / Civil 3D (Win64) | نطاق الإصدار | بيئة التشغيل | المكتبة المحملة تلقائياً |
| :--- | :--- | :--- | :--- |
| **AutoCAD 2020 – 2024** | `R23.1 – R24.3` | `.NET Framework 4.7.2 / 4.8` | `./Contents/net48/CadAiAssistant.dll` |
| **AutoCAD 2025 – 2026+** | `R25.0 – R26.0` | `.NET 8.0 Windows` | `./Contents/net8/CadAiAssistant.dll` |

> *(غير مدعوم على AutoCAD LT أو Mac/Web نظراً لاعتماد إضافات `.NET` على نسخ ويندوز الكاملة).*

---

## 🌟 المميزات الهندسية الرئيسية

### 1. واجهة ثنائية اللغة وموجه أوامر محلي بدون API
- واجهة متكاملة تدعم العربية (`RTL`) والإنجليزية (`LTR`)، ويرد الذكاء الاصطناعي بنفس لغة طلبك.
- تنفيذ أوامر المكتب الفني الفورية مباشرة من صندوق المحادثة **مجاناً بدون استهلاك API**:
  - `تراجع` / `undo` • `حصر` / `boq` • `فحص` / `audit` • `تشطيبات` / `finishes` • `ترقيم الأبواب` / `door schedule` • `لوحة طباعة` / `sheet a3` / `sheet a1` • `مساحة` / `survey` • `ماكرو` / `macros` • `امسح اللوحة` / `erase all`
- حماية أوامر التصميم والإنشاء (مثل *"ارسم شقة واحصر الكميات"*) لتتوجه بالكامل إلى محرك الذكاء الاصطناعي.

### 2. أكواد البناء الدولية والإقليمية (`Building Code Profiles`)
قائمة تغيير سريعة أسفل الشات (`🌍 INTL ▾`) وفي الإعدادات تدعم 6 ملفات أكواد قياسية:

| الكود | المعايير الهندسية المعتمدة | أبرز الاشتراطات |
| :--- | :--- | :--- |
| `🌍 INTL` | **الدولي العام** (`AIA` / `IEC 60364` / `ACI 318`) | باب >= `0.85م` (حمام >= `0.75م`)، ممر >= `1.00م`، غرفة >= `2.20م` / `6.50 م²` |
| `🇪🇬 EGYPT` | **مصر** (`ECP 203` / قانون البناء 119 / الكهرباء المصرية) | غرفة >= `2.50م` / `7.50 م²`، باب >= `0.90م`، ممر >= `1.10م`، `fcu`، `220/380V 50Hz` |
| `🇸🇦 SAUDI` | **السعودية** (`SBC 201 / 304 / 401 / 801`) | ممر >= `1.12م`، دائرة وصول `1.50م`، `fc'`، كهرباء `SEC 230/400V 60Hz` |
| `🇺🇸 USA` | **أمريكا** (`IBC 2021` / `ADA` / `ACI 318` / `NEC`) | باب >= `36"` (`0.91م`)، ممر >= `44"` (`1.12م`)، `120/208V 60Hz`، GFCI/AFCI |
| `🇦🇪 UAE` | **الإمارات** (`كود دبي DBC` / `السعفات` / `DEWA`) | ممر >= `1.20م`، غرفة >= `2.50م` / `9.00 م²`، كهرباء `DEWA 230/400V 50Hz` |
| `🇪🇺 EURO` | **أوروبا وبريطانيا** (`Eurocode 2` / `BS 7671` / `IEC`) | `EN 1992` (`fck`)، باب >= `0.85م`، ممر >= `1.00م`، `230/400V 50Hz` |

### 3. قراءة سياق اللوحة والاسكتشات (`CadInspector + Vision-to-CAD`)
- قراءة الغرف المغلقة وتسمياتها ومساحاتها، مسارات فتح الأبواب، المحاور الإنشائية، خصائص البلوكات (`Attributes`)، ملفات `XREF` المحملة، والعناصر المحددة، بالإضافة لمكتبة بلوكات المكتب `.dwg`.
- إرفاق صور أو اسكتشات يدوية (`.png`, `.jpg`, `.jpeg`, `.webp` حتى 4 ميجابايت) لتحويلها مباشرة إلى رسم أوتوكاد بطبقات وأبعاد قياسية.

### 4. التصحيح الذاتي التلقائي لأكواد AutoLISP (`Self-Healing Loop`)
- مكتبة دوال مساعدة سريعة مدمجة (`ai:*`) للرسم المعماري، الكهربائي والـ IEC 60617، الميكانيكي، المدني والمساحة.
- فحص مسبق لصحة الصيغة والأقواس (`ValidateLisp`) + التقاط أخطاء وقت التشغيل في أوتوكاد وإرسالها تلقائياً للموديل لإصلاحها وإعادة التنفيذ (حتى محاولتين)، مع تجميع كل تنفيذ في **1-Click Undo** واحد (`_UNDO _BE ... _UNDO _E`).

### 5. أدوات المكتب الفني بضغطة واحدة (بدون API)
- **🔍 فحص الجودة والتعارضات (`QA/QC Audit & Clash Check`):** فحص الوحدات، الطبقة `0`، العناصر الصفرية، النصوص الفارغة، البلوكات المكررة، مطابقة أبعاد الأبواب والغرف مع الكود النشط، وكشف تعارض الأعمدة مع مسار فتح الأبواب أو المفاتيح خلف ضلف الأبواب، مع **إصلاح وتنظيف تلقائي**.
- **📊 حصر الكميات والتشطيبات (`BOQ & Finishes Schedule`):** تصدير **Excel CSV** أو جدول أوتوكاد أصلي **Table** للبلوكات والأطوال، وحصر مساحات الأرضيات والوزرات والدهانات (ارتفاع 2.8م) والأسقف لكل غرفة.
- **🔢 الترقيم التلقائي (`Auto-Numbering`):** ترقيم الأبواب (`D1, D2...`) والأعمدة (`C1, C2...`) وإنشاء جدول مواصفات في اللوحة.
- **📍 المساحة ولوحات الطباعة (`Survey & Paper Space Layouts`):** استيراد ملفات `CSV/TXT` لنقاط التوتال ستيشن (`P, E, N, Z, Desc`) على طبقة `C-TOPO-SURV`، وتجهيز لوحات طباعة `A3 / A1` بخرطوشة هندسية و`Viewport` مضبوط.
- **💾 حفظ شات كل مشروع تلقائياً (`Persistent Chat per DWG`):** حفظ واسترجاع محادثات كل لوحة محلياً عند التنقل بين الملفات، مع مكتبة لحفظ وإعادة تشغيل الماكروز.

---

## 🚀 التثبيت السريع (One-Click Install)

1. حمّل أحدث حزمة جاهزة **`CadAiAssistant-Universal-2020-2025.zip`** من صفحة [**GitHub Releases**](https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/releases) وفك الضغط.
2. أغلق **AutoCAD** بالكامل إن كان مفتوحاً، ثم اضغط مرتين على **`Install.bat`**.
3. افتح **AutoCAD** أو **Civil 3D (2020 – 2026+)**:
   - ستفتح النافذة تلقائياً على اليسار، أو اكتب الأمر `AICAD` في شريط الأوامر (واستخدم `AICAD_CONFIG` لإعادة ضبط الإعدادات).
4. أدخل مفتاح **OpenRouter** المجاني من [openrouter.ai/keys](https://openrouter.ai/keys) (أو مفتاح **Gemini** / **OpenAI**) واضغط **حفظ وتفعيل**.

لإلغاء التثبيت في أي وقت، أغلق أوتوكاد واضغط مرتين على **`Uninstall.bat`**.

---

## 🛠️ البناء من الكود المصدري (Build from Source)

يتطلب **.NET 8.0 SDK** على نظام Windows x64 (يُترجم كلاً من `net472` لأوتوكاد 2020–2024 و`net8.0-windows` لأوتوكاد 2025+ عبر حزم NuGet الرسمية `AutoCAD.NET`):

```powershell
git clone https://github.com/MichaelElmashat/AutoCAD-AI-Assistant.git
cd AutoCAD-AI-Assistant

dotnet restore CadAiAssistant.csproj
.\build.ps1
.\pack.ps1
```

---

## 📄 الترخيص والمساهمة

المشروع مرخص بالكامل برخصة مفتوحة المصدر **[MIT License](LICENSE)** — المساهمات مرحب بها وفق دليل **[CONTRIBUTING.md](CONTRIBUTING.md)**.

<p align="center">
  <strong>تطوير: المهندس مايكل المشاط (Eng. Michael Elmashat)</strong>
</p>

</div>
