namespace CarWash.Hub.Application.Features.Site.Catalog;

/// <summary>The public site's texts, in the order they appear on the page.</summary>
/// <remarks>
/// Layer: Application. The defaults are the design template's own wording, word for word - they are
/// the seed. A key's prefix (before the dot) is the section it is edited under.
/// </remarks>
public static partial class SiteCatalog
{
    private static SiteTextEntry L(string key, string label, string labelAr, string en, string ar, int max = 200) =>
        new(key, key[..key.IndexOf('.', StringComparison.Ordinal)], SiteTextKind.Line, max, label, labelAr, en, ar);

    private static SiteTextEntry P(string key, string label, string labelAr, string en, string ar, int max = 1500) =>
        new(key, key[..key.IndexOf('.', StringComparison.Ordinal)], SiteTextKind.Paragraph, max, label, labelAr, en, ar);

    private static readonly SiteTextEntry[] TextEntries =
    [
        // Header
        L("header.navAbout", "Menu: About", "القائمة: من نحن", "About", "من نحن", 40),
        L("header.navWashMe", "Menu: product", "القائمة: المنتج", "WASH ME", "اغسلني", 40),
        L("header.navStations", "Menu: stations", "القائمة: المحطات", "Stations", "المحطات", 40),
        L("header.navPartners", "Menu: partnership", "القائمة: الشراكة", "Partners", "الشراكة", 40),
        L("header.navContact", "Menu: contact", "القائمة: تواصل", "Contact", "تواصل معنا", 40),
        L("header.switch", "Language button", "زر اللغة", "عربي", "English", 20),
        L("header.switchLabel", "Language button (screen readers)", "زر اللغة (لقارئ الشاشة)", "التبديل إلى العربية", "Switch to English", 60),

        // Hero
        L("hero.topLine", "Top line", "السطر العلوي", "CLOUD ROUTE TECH · SELF-SERVICE MACHINES", "مسار السحاب لماكينات البيع الذاتي", 120),
        L("hero.h1a", "Headline, line 1", "العنوان، السطر الأول", "Self-service wash", "حلول غسيل ذاتي", 60),
        L("hero.h1b", "Headline, line 2", "العنوان، السطر الثاني", "solutions, made in", "بصناعة", 60),
        L("hero.h1c", "Headline, gold word", "العنوان، الكلمة الذهبية", "Jordan", "أردنية", 40),
        L("hero.lead", "Lead line", "السطر الرئيسي", "Make your station every driver’s first choice.", "ميّز محطتك وخليها الخيار الأول لكل صاحب سيارة.", 160),
        P("hero.sub", "Introduction", "المقدمة", "A Jordanian company that manufactures, develops and distributes self-service car wash machines for fuel stations and EV charging stations.", "شركة أردنية متخصصة في تصنيع وتطوير وتوزيع أجهزة غسيل السيارات بنظام الخدمة الذاتية، لمحطات الوقود ومحطات الشحن الكهربائي.", 400),
        L("hero.ctaFind", "Button: find a station", "زر: أقرب محطة", "Find a station", "اعثر على أقرب محطة", 60),
        L("hero.ctaPartner", "Button: partnership", "زر: الشراكة", "Add WASH ME to your station", "أضف اغسلني لمحطتك", 60),
        L("hero.imageAlt", "Hero photo description", "وصف الصورة الرئيسية", "A freshly washed car at a self-service bay", "سيارة بعد الغسيل في محطة خدمة ذاتية", 160),
        L("hero.sticker", "Round sticker", "الملصق الدائري", "Smart wash", "غسيل ذكي", 24),
        L("hero.stickerSub", "Round sticker, small line", "الملصق الدائري، السطر الصغير", "24/7", "24/7", 12),
        L("hero.routeTitle", "Solutions route title", "عنوان مسار الحلول", "Our solutions route", "مسار حلولنا", 80),

        // Shared labels
        L("common.live", "Status: open now", "الحالة: تعمل الآن", "Open now", "تعمل الآن", 40),
        L("common.liveNow", "Status: available now", "الحالة: متوفر الآن", "Available now", "متوفر الآن", 40),
        L("common.soon", "Status: coming soon", "الحالة: قريباً", "Coming soon", "قريباً", 40),
        L("common.onWay", "Status: on the way", "الحالة: في الطريق", "On the way", "في الطريق", 40),
        L("common.new", "Status: new", "الحالة: جديد", "New", "جديد", 30),
        L("common.previewBanner", "Preview banner", "شريط المعاينة", "Preview — this version is not published", "معاينة — هذه النسخة غير منشورة", 120),
        L("common.notFoundTitle", "Page not found: title", "صفحة غير موجودة: العنوان", "This page does not exist", "هذه الصفحة غير موجودة", 120),
        L("common.notFoundBody", "Page not found: text", "صفحة غير موجودة: النص", "The link may be wrong or the page may have moved.", "ربما الرابط غير صحيح أو أن الصفحة نُقلت.", 300),
        L("common.errorTitle", "Error page: title", "صفحة الخطأ: العنوان", "Something went wrong", "حدث خطأ ما", 120),
        L("common.errorBody", "Error page: text", "صفحة الخطأ: النص", "Please try again in a moment, or call us.", "حاول مرة أخرى بعد قليل، أو اتصل بنا.", 300),
        L("common.comingSoonTitle", "Before first publish: title", "قبل أول نشر: العنوان", "Our site is on its way", "موقعنا في الطريق", 120),
        L("common.backHome", "Link back home", "رابط العودة للرئيسية", "Back to the home page", "العودة إلى الصفحة الرئيسية", 80),
        L("common.shareImageAlt", "Sharing picture description", "وصف صورة المشاركة", "WASH ME self-service car wash by Cloud Route Tech, made in Jordan", "ماكينة اغسلني للغسيل الذاتي من مسار السحاب، صناعة أردنية", 160),

        // Banner
        L("banner.imageAlt", "Banner description", "وصف البانر", "WASH ME self-service wash machine", "ماكينة اغسلني للغسيل الذاتي", 160),
        L("banner.caption", "Banner caption", "تعليق البانر", "A WASH ME machine at one of our stations", "ماكينة اغسلني في إحدى محطاتنا", 160),

        // 01 About
        L("about.kicker", "Section label", "اسم القسم", "About us", "من نحن", 60),
        L("about.title", "Title", "العنوان", "Made in Jordan, by local hands.", "صناعة أردنية بأيادٍ محلية.", 160),
        P("about.body", "Text", "النص", "Cloud Route Tech (Masar Al-Sahab Self-Service Machines) is a Jordanian company launched in April 2026 to bring modern solutions to the car services sector, combining ease of use, speed and low cost, available around the clock. We build local solutions that fit market needs and give station owners new ways to diversify their services and earn extra income.", "مسار السحاب لماكينات البيع الذاتي شركة أردنية انطلقت في نيسان 2026، بهدف تقديم حلول عصرية لقطاع خدمات السيارات تجمع بين سهولة الاستخدام والسرعة والتكلفة الاقتصادية، مع إتاحة الخدمة على مدار الساعة. نطوّر حلولاً محلية تواكب احتياجات السوق، وتمنح أصحاب المحطات فرصاً جديدة لتنويع خدماتهم وتحقيق دخل إضافي."),
        L("about.imageAlt", "Photo description", "وصف الصورة", "A driver washing his own car at a self-service bay", "شخص يغسل سيارته بنفسه في محطة خدمة ذاتية", 160),
        L("about.visionTitle", "Vision: title", "الرؤية: العنوان", "Our vision", "رؤيتنا", 60),
        P("about.vision", "Vision: text", "الرؤية: النص", "To be a leading manufacturer and developer of self-service car wash solutions in Jordan and the region, and to help advance the car services sector through local industry and innovation.", "أن نكون من الشركات الرائدة في تصنيع وتطوير حلول غسيل السيارات ذاتية الخدمة في الأردن والمنطقة، وأن نسهم في تطوير قطاع خدمات السيارات من خلال الصناعة المحلية والابتكار.", 600),
        L("about.missionTitle", "Mission: title", "الرسالة: العنوان", "Our mission", "رسالتنا", 60),
        P("about.mission", "Mission: text", "الرسالة: النص", "To deliver practical, affordable solutions that meet users’ needs and create added value for our partners through a partnership model built on mutual benefit.", "تقديم حلول عملية واقتصادية تلبي احتياجات المستخدمين، وتحقق قيمة مضافة لشركائنا من خلال نموذج شراكة قائم على المنفعة المتبادلة.", 600),
        L("about.valuesTitle", "Values: title", "القيم: العنوان", "Our values", "قيمنا", 60),

        // 02 WASH ME
        L("washme.kicker", "Section label", "اسم القسم", "Our product", "منتجنا", 60),
        L("washme.title", "Product name", "اسم المنتج", "اغسلني", "اغسلني", 40),
        L("washme.titleLatin", "Product name, Latin", "اسم المنتج بالحروف اللاتينية", "WASH ME", "WASH ME", 40),
        P("washme.desc", "Description", "الوصف", "A self-service car wash machine, manufactured and developed locally. It gives drivers a complete cleaning experience and lets station owners add a modern service to their sites.", "ماكينة غسيل سيارات ذاتية الخدمة، مصنّعة ومطوّرة محلياً، توفر للمستخدم تجربة تنظيف متكاملة، وتتيح لأصحاب المحطات إضافة خدمة عصرية إلى مواقعهم.", 600),
        L("washme.imageAlt", "Machine photo description", "وصف صورة الماكينة", "A WASH ME machine washing a car", "ماكينة اغسلني أثناء غسيل سيارة", 160),
        L("washme.stepsTitle", "Steps: title", "الخطوات: العنوان", "A wash in a few simple steps", "تجربة غسيل بخطوات بسيطة", 100),
        L("washme.pricesTitle", "Prices: title", "الأسعار: العنوان", "Affordable services", "خدمات بأسعار اقتصادية", 100),
        L("washme.pricesSub", "Prices: subtitle", "الأسعار: العنوان الفرعي", "Several services, prices within everyone’s reach.", "خدمات متنوعة وأسعار في متناول الجميع.", 160),
        L("washme.currency", "Currency", "العملة", "JOD", "دينار", 20),
        L("washme.soonBig", "Big \"soon\" word", "كلمة \"قريباً\" الكبيرة", "Soon", "قريباً", 30),
        P("washme.upcomingDesc", "Upcoming solutions: text", "الحلول القادمة: النص", "WASH ME is the first stop on our route. New solutions will be announced in the coming months.", "اغسلني أول محطة على مسارنا. نعمل على حلول جديدة سنعلن عنها خلال الأشهر القادمة.", 400),

        // 03 Smart system
        L("system.kicker", "Section label", "اسم القسم", "Smart management", "نظام الإدارة الذكي", 60),
        L("system.titleA", "Title, line 1", "العنوان، السطر الأول", "From traditional washing", "من الغسيل التقليدي", 80),
        L("system.titleB", "Title, line 2 (blue)", "العنوان، السطر الثاني (أزرق)", "to smart washing", "إلى الغسيل الذكي", 80),
        P("system.body", "Text", "النص", "With WASH ME you get complete oversight of your business and control every detail of your investment through the smart management system, oversight traditional car washes cannot offer.", "مع اغسلني تتمتع برقابة متكاملة على أعمالك وتتحكم بتفاصيل استثمارك من خلال نظام الإدارة الذكي، رقابة لا يوفرها الغسيل التقليدي.", 600),
        L("system.tagline", "Gold closing line", "السطر الذهبي الختامي", "Full oversight, smarter management, more room to grow your profit.", "رقابة متكاملة، إدارة أذكى، وفرص أكبر لزيادة أرباحك.", 160),
        L("system.sticker", "Round sticker", "الملصق الدائري", "Live control", "رقابة لحظية", 24),
        L("system.dashTitle", "Dashboard: title", "اللوحة: العنوان", "Smart dashboard", "لوحة الإدارة الذكية", 60),
        L("system.liveTag", "Dashboard: live tag", "اللوحة: وسم مباشر", "Live", "مباشر", 20),
        L("system.sales", "Dashboard: sales", "اللوحة: المبيعات", "Today’s sales", "مبيعات اليوم", 40),
        L("system.machines", "Dashboard: machines", "اللوحة: الماكينات", "Machine status", "حالة الماكينات", 40),
        L("system.top", "Dashboard: most used", "اللوحة: الأكثر استخداماً", "Most-used services", "الخدمات الأكثر استخداماً", 60),
        L("system.levels", "Dashboard: levels", "اللوحة: المستويات", "Supply levels", "مستويات المواد", 40),
        L("system.water", "Dashboard: water", "اللوحة: المياه", "Water", "المياه", 20),
        L("system.soap", "Dashboard: soap", "اللوحة: الصابون", "Soap", "الصابون", 20),
        L("system.daily", "Dashboard: daily report", "اللوحة: تقرير يومي", "Daily report", "تقرير يومي", 30),
        L("system.period", "Dashboard: custom period", "اللوحة: فترة محددة", "Custom period", "فترة محددة", 30),
        L("system.prices", "Dashboard: prices", "اللوحة: الأسعار", "Prices", "الأسعار", 30),

        // 04 Stations
        L("stations.kicker", "Section label", "اسم القسم", "Our network", "شبكة انتشارنا", 60),
        L("stations.title", "Title", "العنوان", "Find your nearest wash", "اعثر على أقرب مغسلة", 100),
        P("stations.sub", "Text ({stations} and {governorates} fill in the counts)", "النص ({stations} و{governorates} تُستبدل بالأعداد)", "{stations} stations in {governorates} governorates, and the network keeps growing. Pick a station to see where it is and get directions.", "{stations} محطات في {governorates} محافظات، وشبكة تتوسع باستمرار. اختر محطة لترى موقعها واحصل على الاتجاهات.", 400),
        L("stations.statStations", "Count label: stations", "تسمية العدد: المحطات", "Stations running", "محطات قائمة", 40),
        L("stations.statGovernorates", "Count label: governorates", "تسمية العدد: المحافظات", "Governorates", "محافظات", 40),
        L("stations.all", "Filter: all", "التصفية: الكل", "All", "الكل", 20),
        L("stations.search", "Search box", "مربع البحث", "Search by station or area", "ابحث باسم المحطة أو المنطقة", 80),
        L("stations.filterLabel", "Filters (screen readers)", "التصفية (لقارئ الشاشة)", "Filter stations", "تصفية المحطات", 60),
        L("stations.mapLabel", "Map (screen readers)", "الخريطة (لقارئ الشاشة)", "WASH ME stations map", "خريطة محطات اغسلني", 80),
        L("stations.mapNote", "Map note", "ملاحظة الخريطة", "Illustrative map", "خريطة توضيحية", 40),
        L("stations.empty", "No results", "لا نتائج", "No matching stations", "لا توجد محطات مطابقة", 80),
        L("stations.address", "Label: location", "التسمية: الموقع", "Location", "الموقع", 30),
        L("stations.hours", "Label: hours", "التسمية: ساعات العمل", "Hours", "ساعات العمل", 30),
        L("stations.hours247", "Default hours: open", "الساعات الافتراضية: مفتوحة", "Open 24/7", "على مدار الساعة 24/7", 60),
        L("stations.hoursSoon", "Default hours: coming soon", "الساعات الافتراضية: قريباً", "Opening: [Date]", "موعد الافتتاح: [التاريخ]", 60),
        L("stations.directions", "Button: directions", "زر: الاتجاهات", "Get directions", "احصل على الاتجاهات", 40),
        L("stations.joinUs", "Button: coming-soon station", "زر: محطة قادمة", "Partner with us", "كن شريكاً معنا", 40),
        L("stations.unknownGovernorate", "Governorate not decided yet", "محافظة غير محددة بعد", "[Governorate]", "[المحافظة]", 40),

        // 05 Partners
        L("partners.kicker", "Section label", "اسم القسم", "Partnership", "الشراكة", 60),
        L("partners.tagline", "Tagline", "الشعار", "Your Location. Our Technology. Shared Growth.", "Your Location. Our Technology. Shared Growth.", 120),
        L("partners.title", "Title", "العنوان", "More than a wash machine: a new way to grow your business.", "أكثر من مجرد ماكينة غسيل، فرصة جديدة لتطوير أعمالك.", 160),
        P("partners.body", "Text", "النص", "We offer a partnership model to supply and run WASH ME machines at your station, so you can add a new service and earn extra income without buying the machine or handling its technical operation.", "نقدم نموذج شراكة لتوفير وتشغيل ماكينات اغسلني داخل المحطات، بما يتيح لأصحابها إضافة خدمة جديدة وتحقيق دخل إضافي دون الحاجة إلى شراء الماكينة أو إدارة عملياتها الفنية.", 600),
        L("partners.line", "Bold line", "السطر العريض", "You provide the location. We take care of the rest.", "أنت توفر الموقع، ونحن نتولى الباقي.", 120),
        L("partners.sectorsTitle", "Sectors: title", "القطاعات: العنوان", "Who it is for", "القطاعات المستهدفة", 60),
        L("partners.valueTitle", "Added value: title", "القيمة المضافة: العنوان", "Added value for your business", "قيمة مضافة لأعمالك", 100),
        L("partners.providesTitle", "What we provide: title", "التزاماتنا: العنوان", "What Cloud Route Tech provides", "التزامات مسار السحاب", 100),
        L("partners.requiresTitle", "What the station provides: title", "التزامات المحطة: العنوان", "What the station provides", "التزامات المحطة", 100),
        L("partners.optionsTitle", "Options: title", "الخيارات: العنوان", "Partnership options that fit your business", "خيارات شراكة تناسب أعمالك", 100),
        L("partners.companyLabel", "Share label: company", "تسمية الحصة: الشركة", "Company", "للشركة", 30),
        L("partners.stationLabel", "Share label: station", "تسمية الحصة: المحطة", "Station", "للمحطة", 30),
        L("partners.exampleTitle", "Example: title", "المثال: العنوان", "Illustrative revenue split", "مثال توضيحي لتوزيع الإيرادات", 100),
        L("partners.exampleSub", "Example: assumptions", "المثال: الافتراضات", "Assuming monthly sales of 1,000 JOD and water and electricity costs of 100 JOD.", "بافتراض مبيعات شهرية بقيمة 1,000 دينار، وتكاليف مياه وكهرباء بقيمة 100 دينار.", 300),
        L("partners.exampleH0", "Example: column 1", "المثال: العمود الأول", "Item", "البيان", 60),
        L("partners.exampleH1", "Example: column 2", "المثال: العمود الثاني", "Option one 65/35", "الخيار الأول 65/35", 60),
        L("partners.exampleH2", "Example: column 3", "المثال: العمود الثالث", "Option two 50/50", "الخيار الثاني 50/50", 60),
        P("partners.exampleNote", "Example: footnote", "المثال: الحاشية", "* Figures are hypothetical, to illustrate how revenue is split. They are not a forecast or guarantee of future sales or profit. Partnership duration and details are set in a written contract signed by both parties.", "* الأرقام افتراضية لتوضيح آلية توزيع الإيرادات، ولا تمثل توقعاً أو ضماناً للمبيعات أو الأرباح المستقبلية. تُحدد مدة الشراكة وتفاصيلها بموجب عقد مكتوب وموقع من الطرفين.", 600),
        L("partners.joinTitle", "Join box: title", "صندوق الانضمام: العنوان", "Make your station part of the WASH ME network", "لتكن محطتك جزءاً من شبكة اغسلني", 120),
        L("partners.joinButton", "Join box: button", "صندوق الانضمام: الزر", "Request a partnership", "اطلب شراكة", 40),

        // 06 Frequently asked questions (not in the design template; shown only while it has questions)
        L("faq.kicker", "Section label", "اسم القسم", "FAQ", "الأسئلة الشائعة", 60),
        L("faq.title", "Title", "العنوان", "Questions drivers and station owners ask", "أسئلة يطرحها السائقون وأصحاب المحطات", 160),

        // 07 Contact
        L("contact.kicker", "Section label", "اسم القسم", "Contact", "تواصل معنا", 60),
        L("contact.title", "Title", "العنوان", "Partner with WASH ME and be part of the future of car washing.", "كن شريكاً لاغسلني، وكن جزءاً من مستقبل غسيل السيارات.", 160),
        P("contact.body", "Text", "النص", "Get in touch to learn about our self-service wash solutions, the smart management system and the partnership options available.", "تواصل معنا للتعرف على حلول الغسيل الذاتي ونظام الإدارة الذكي وخيارات الشراكة المتاحة.", 400),
        L("contact.facebookLabel", "Facebook link text", "نص رابط فيسبوك", "Follow us on Facebook", "تابعنا على فيسبوك", 80),
        L("contact.name", "Form: name", "النموذج: الاسم", "Name", "الاسم", 40),
        L("contact.phone", "Form: phone", "النموذج: الهاتف", "Phone", "رقم الهاتف", 40),
        L("contact.topic", "Form: topic", "النموذج: الموضوع", "Topic", "الموضوع", 40),
        L("contact.message", "Form: message", "النموذج: الرسالة", "Your message", "رسالتك", 40),
        L("contact.send", "Form: button", "النموذج: الزر", "Send", "إرسال", 30),
        L("contact.sending", "Form: while sending", "النموذج: أثناء الإرسال", "Sending…", "جارٍ الإرسال…", 40),
        L("contact.sent", "Form: sent", "النموذج: تم الإرسال", "Thank you. We received your message and will contact you soon.", "شكراً لك. وصلتنا رسالتك وسنتواصل معك قريباً.", 200),
        L("contact.failed", "Form: not sent", "النموذج: لم يُرسل", "Your message could not be sent. Please try again or call us.", "تعذّر إرسال رسالتك. حاول مرة أخرى أو اتصل بنا.", 200),
        L("contact.tooMany", "Form: too many messages", "النموذج: رسائل كثيرة", "Too many messages were sent from your connection. Please try again later or call us.", "تم إرسال رسائل كثيرة من اتصالك. حاول لاحقاً أو اتصل بنا.", 200),
        L("contact.expired", "Form: expired", "النموذج: انتهت الصلاحية", "The form has expired. Reload the page and try again.", "انتهت صلاحية النموذج. أعد تحميل الصفحة وحاول مجدداً.", 200),
        L("contact.previewOff", "Form: disabled in preview", "النموذج: معطّل في المعاينة", "The form does not send in preview.", "النموذج لا يُرسل في وضع المعاينة.", 120),

        // Footer
        L("footer.name", "Company name", "اسم الشركة", "Cloud Route Tech", "مسار السحاب لماكينات البيع الذاتي", 100),
        P("footer.desc", "Description", "الوصف", "Self-service car wash solutions, built and developed in Jordan for fuel and EV charging stations.", "حلول غسيل سيارات ذاتية الخدمة، مصنّعة ومطوّرة في الأردن لمحطات الوقود ومحطات الشحن الكهربائي.", 300),
        L("footer.linksTitle", "Links: title", "الروابط: العنوان", "Site", "الموقع", 40),
        L("footer.networkTitle", "Stations: title", "المحطات: العنوان", "Our stations", "محطاتنا", 40),
        L("footer.more", "Stations: closing line", "المحطات: السطر الختامي", "And the network keeps growing.", "والشبكة تتوسع باستمرار.", 100),
        L("footer.contactTitle", "Contact: title", "التواصل: العنوان", "Contact", "تواصل", 40),
        L("footer.available", "Availability line", "سطر التوفر", "Service available 24/7", "الخدمة متاحة 24/7", 60),
        L("footer.top", "Back-to-top button", "زر العودة للأعلى", "Back to top", "للأعلى", 30),
        L("footer.rights", "Copyright", "حقوق النشر", "© 2026 Cloud Route Tech (Masar Al-Sahab Self-Service Machines)", "© 2026 شركة مسار السحاب لماكينات البيع الذاتي", 160),
        L("footer.madeIn", "Made in Jordan line", "سطر صناعة أردنية", "Made in Jordan, by local hands", "صناعة أردنية بأيادٍ محلية · MADE IN JORDAN", 120),
        L("footer.sealLabel", "Seal (screen readers)", "الختم (لقارئ الشاشة)", "Made in Jordan, 100% local seal", "ختم صناعة أردنية 100%", 80),
        L("footer.stationsUnit", "Word after a station count", "الكلمة بعد عدد المحطات", "stations", "محطات", 30),
        L("footer.stationsDual", "Two stations (Arabic dual)", "محطتان (صيغة المثنى)", "stations", "محطتان", 30),
    ];
}
