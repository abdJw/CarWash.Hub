using CarWash.Hub.Domain.Enums;

namespace CarWash.Hub.Application.Features.Site.Catalog;

/// <summary>The public site's repeating lists, with the template's entries.</summary>
/// <remarks>
/// Layer: Application. Some lists have a fixed length because the layout is built for it: the steps
/// sit on a four-column line, the dashboard has four bars and the route has three stops.
/// </remarks>
public static partial class SiteCatalog
{
    private static SiteListFieldSpec F(SiteListField field, string label, string labelAr, int max = 300) => new(field, label, labelAr, max);

    private static SiteListSeed S(string en, string ar) => new() { Title = en, TitleAr = ar };

    private static readonly SiteListFieldSpec ItemTitle = F(SiteListField.Title, "Text", "النص", 200);

    private static readonly SiteListDefinition[] ListEntries =
    [
        new("hero.stats", "hero", "Hero figures", "أرقام القسم الرئيسي",
            [F(SiteListField.Value, "Figure ({stations} and {governorates} fill in the counts)", "الرقم ({stations} و{governorates} تُستبدل بالأعداد)", 20), F(SiteListField.Title, "Label", "التسمية", 60)],
            2, 6,
            [
                new() { Value = "{stations}", Title = "Stations running", TitleAr = "محطات قائمة" },
                new() { Value = "{governorates}", Title = "Governorates in Jordan", TitleAr = "محافظات في الأردن" },
                new() { Value = "24/7", Title = "Round-the-clock service", TitleAr = "خدمة على مدار الساعة" },
                new() { Value = "100%", Title = "Locally manufactured", TitleAr = "تصنيع محلي" },
            ]),

        new("hero.route", "hero", "Solutions route stops", "محطات مسار الحلول",
            [F(SiteListField.Title, "Name", "الاسم", 60), F(SiteListField.Status, "Status", "الحالة")],
            3, 3,
            [
                new() { Title = "WASH ME · اغسلني", TitleAr = "اغسلني · WASH ME", Status = SiteItemStatus.Live },
                new() { Title = "[Next solution]", TitleAr = "[الحل القادم]", Status = SiteItemStatus.Soon },
                new() { Title = "[Future solution]", TitleAr = "[حل مستقبلي]", Status = SiteItemStatus.OnTheWay },
            ]),

        new("marquee.items", "marquee", "Moving strip phrases", "عبارات الشريط المتحرك",
            [F(SiteListField.Title, "Phrase", "العبارة", 60)],
            1, 12,
            [
                S("Wash it yourself", "نظفها بإيدك"),
                S("Save money", "ووفر على جيبك"),
                S("Smart wash 24/7", "غسيل ذكي 24/7"),
                S("Made in Jordan", "صناعة أردنية"),
                S("WASH ME اغسلني", "اغسلني WASH ME"),
            ]),

        new("about.values", "about", "Values", "القيم",
            [ItemTitle],
            1, 10,
            [
                S("Innovation & development", "الابتكار والتطوير"),
                S("Quality & efficiency", "الجودة والكفاءة"),
                S("Reliability & commitment", "الموثوقية والالتزام"),
                S("Sustainable partnerships", "الشراكات المستدامة"),
                S("Pride in Jordanian industry", "الاعتزاز بالصناعة الأردنية"),
            ]),

        new("washme.features", "washme", "Features", "المزايا",
            [ItemTitle],
            1, 12,
            [
                S("Water wash", "الغسيل بالماء"),
                S("Soap wash", "الغسيل بالصابون"),
                S("Interior vacuum cleaning", "التنظيف الداخلي بالمكنسة"),
                S("Coin payment system", "نظام دفع بالعملات المعدنية"),
                S("Digital screen showing usage time", "شاشة رقمية لعرض مدة الاستخدام"),
                S("Easy-to-use control panel", "لوحة تحكم سهلة الاستخدام"),
                S("Available 24/7", "الخدمة على مدار الساعة"),
                S("Local maintenance & technical support", "صيانة ودعم فني محلي"),
            ]),

        new("washme.steps", "washme", "Steps", "الخطوات",
            [F(SiteListField.Title, "Step", "الخطوة", 40), F(SiteListField.Subtitle, "Detail", "التفصيل", 80)],
            4, 4,
            [
                new() { Title = "Choose a service", TitleAr = "اختر الخدمة", Subtitle = "On the control panel", SubtitleAr = "من لوحة التحكم" },
                new() { Title = "Pay", TitleAr = "ادفع", Subtitle = "With coins", SubtitleAr = "بالعملات المعدنية" },
                new() { Title = "Start washing", TitleAr = "ابدأ الغسيل", Subtitle = "With the dedicated tools", SubtitleAr = "بالأدوات المخصصة" },
                new() { Title = "Track your time", TitleAr = "تابع الوقت", Subtitle = "On the digital screen", SubtitleAr = "على الشاشة الرقمية" },
            ]),

        new("washme.prices", "washme", "Prices", "الأسعار",
            [
                F(SiteListField.Title, "Service", "الخدمة", 80),
                F(SiteListField.Subtitle, "Small line under it (often the other language)", "السطر الصغير تحتها (غالباً باللغة الأخرى)", 80),
                F(SiteListField.Value, "Price", "السعر", 12),
            ],
            1, 8,
            [
                new() { Title = "Water wash", TitleAr = "الغسيل بالماء", Subtitle = "الغسيل بالماء", SubtitleAr = "Water Wash", Value = "0.50" },
                new() { Title = "Soap wash", TitleAr = "الغسيل بالصابون", Subtitle = "الغسيل بالصابون", SubtitleAr = "Soap Wash", Value = "0.50" },
                new() { Title = "Interior vacuum", TitleAr = "التنظيف الداخلي بالمكنسة", Subtitle = "التنظيف الداخلي", SubtitleAr = "Vacuum Cleaning", Value = "0.50" },
                new() { Title = "Additional water wash", TitleAr = "خيار إضافي للغسيل بالماء", Subtitle = "خيار إضافي", SubtitleAr = "Additional Water Wash", Value = "0.25" },
            ]),

        new("system.items", "system", "Capabilities", "القدرات",
            [ItemTitle],
            1, 10,
            [
                S("Monitor every machine in real time", "متابعة جميع الماكينات لحظة بلحظة"),
                S("Control service prices and run time", "التحكم بأسعار الخدمات ومدة تشغيلها"),
                S("Track water and soap levels", "مراقبة مستويات المياه والصابون"),
                S("Usage statistics reports", "تقارير إحصائية لمعدلات الاستخدام"),
                S("Daily or custom-period financial reports", "تقارير مالية يومية أو لفترات محددة"),
                S("See the most-used machines and services", "معرفة الأجهزة والخدمات الأكثر استخداماً"),
            ]),

        new("system.bars", "system", "Dashboard bars", "أعمدة اللوحة",
            [F(SiteListField.Title, "Label", "التسمية", 20)],
            4, 4,
            [S("Water", "ماء"), S("Soap", "صابون"), S("Vacuum", "مكنسة"), S("Extra", "إضافي")]),

        new("partners.sectors", "partners", "Sectors", "القطاعات",
            [ItemTitle],
            1, 10,
            [
                S("EV charging stations", "محطات شحن السيارات الكهربائية"),
                S("Fuel stations", "محطات الوقود"),
                S("Car service centers", "مراكز خدمات السيارات"),
                S("Shopping centers", "المراكز التجارية"),
                S("Car parks", "مواقف السيارات"),
                S("Investment projects & facilities", "المنشآت والمشاريع الاستثمارية"),
            ]),

        new("partners.values", "partners", "Added value", "القيمة المضافة",
            [F(SiteListField.Title, "Title", "العنوان", 80), F(SiteListField.Subtitle, "Text", "النص", 300)],
            1, 9,
            [
                new() { Title = "Extra income", TitleAr = "مصدر دخل إضافي", Subtitle = "New revenue by adding a service to your existing business.", SubtitleAr = "إيرادات جديدة من خلال إضافة خدمة إلى نشاطك التجاري القائم." },
                new() { Title = "No machine purchase", TitleAr = "دون تكلفة شراء الماكينة", Subtitle = "We supply, install and run the machine under the partnership.", SubtitleAr = "نتولى توفير الماكينة وتركيبها وتشغيلها ضمن نموذج الشراكة." },
                new() { Title = "More services", TitleAr = "تنويع الخدمات", Subtitle = "A fuller experience for your customers, with new wash options.", SubtitleAr = "تجربة أكثر تكاملاً لعملاء المحطة وخيارات غسيل جديدة." },
                new() { Title = "More customers", TitleAr = "استقطاب العملاء", Subtitle = "One more reason to visit your station, and to come back.", SubtitleAr = "سبب إضافي لزيارة المحطة وتكرار الزيارة." },
                new() { Title = "Efficient operation", TitleAr = "الكفاءة التشغيلية", Subtitle = "Self-service, so no dedicated washer is needed for each car.", SubtitleAr = "نظام خدمة ذاتية لا يتطلب عامل غسيل مخصصاً لكل عملية." },
                new() { Title = "Maintenance & support", TitleAr = "الصيانة والدعم الفني", Subtitle = "We monitor the machine and handle maintenance and repairs.", SubtitleAr = "نتابع أداء الماكينة ونجري الصيانة والإصلاحات اللازمة." },
            ]),

        new("partners.provides", "partners", "What we provide", "التزاماتنا",
            [ItemTitle],
            1, 10,
            [
                S("The wash machine", "توفير ماكينة الغسيل"),
                S("Installation and setup", "تركيب الماكينة وتشغيلها"),
                S("Performance monitoring and readiness checks", "متابعة أداء الماكينة والتأكد من جاهزيتها"),
                S("Maintenance and repairs when needed", "إجراء الصيانة والإصلاحات اللازمة عند الحاجة"),
                S("Technical support and operational follow-up", "توفير الدعم الفني ومتابعة التشغيل"),
            ]),

        new("partners.requires", "partners", "What the station provides", "التزامات المحطة",
            [ItemTitle],
            1, 10,
            [
                S("A suitable spot to install the machine", "توفير الموقع المناسب لتركيب الماكينة"),
                S("A water line connected to the machine", "توصيل خط المياه إلى الماكينة"),
                S("The electricity supply needed to run it", "توفير مصدر الكهرباء اللازم للتشغيل"),
            ]),

        new("partners.options", "partners", "Partnership options", "خيارات الشراكة",
            [
                F(SiteListField.Title, "Option name", "اسم الخيار", 60),
                F(SiteListField.Value, "Big ratio text", "نص النسبة الكبير", 20),
                F(SiteListField.Number, "Company share, %", "حصة الشركة، %"),
            ],
            1, 3,
            [
                new()
                {
                    Title = "Option one", TitleAr = "الخيار الأول", Value = "65 / 35", Number = 65,
                    Children =
                    [
                        S("Total machine sales are calculated for the agreed period.", "احتساب إجمالي مبيعات الماكينة خلال الفترة المتفق عليها."),
                        S("Actual water and electricity costs are deducted from total sales.", "خصم تكاليف استهلاك المياه والكهرباء الفعلية من إجمالي المبيعات."),
                        S("The net amount is split 65% to the company and 35% to the station.", "توزيع صافي المبلغ المتبقي بنسبة 65% للشركة و35% للمحطة."),
                    ],
                },
                new()
                {
                    Title = "Option two", TitleAr = "الخيار الثاني", Value = "50 / 50", Number = 50,
                    Children =
                    [
                        S("The station covers all water and electricity costs.", "تتحمل المحطة تكاليف استهلاك المياه والكهرباء بالكامل."),
                        S("Water and electricity are not deducted from sales before the split.", "لا يتم خصم تكاليف المياه والكهرباء من المبيعات قبل التوزيع."),
                        S("Total machine sales are split equally between the company and the station.", "توزيع إجمالي مبيعات الماكينة بالتساوي بين الشركة والمحطة."),
                    ],
                },
            ],
            ChildLabel: "Point", ChildLabelAr: "نقطة", MaxChildren: 6),

        new("partners.example", "partners", "Example table rows", "صفوف جدول المثال",
            [
                F(SiteListField.Title, "Row", "البند", 120),
                F(SiteListField.Subtitle, "Option one", "الخيار الأول", 60),
                F(SiteListField.Detail, "Option two", "الخيار الثاني", 60),
                F(SiteListField.Flag, "Highlighted row", "صف مميز"),
            ],
            1, 10,
            [
                new() { Title = "Total sales", TitleAr = "إجمالي المبيعات", Subtitle = "1,000 JOD", SubtitleAr = "1,000 د.أ", Detail = "1,000 JOD", DetailAr = "1,000 د.أ" },
                new() { Title = "Water & electricity costs", TitleAr = "تكاليف المياه والكهرباء", Subtitle = "100 JOD", SubtitleAr = "100 د.أ", Detail = "Paid by station", DetailAr = "تتحملها المحطة" },
                new() { Title = "Amount to split", TitleAr = "المبلغ القابل للتوزيع", Subtitle = "900 JOD", SubtitleAr = "900 د.أ", Detail = "1,000 JOD", DetailAr = "1,000 د.أ" },
                new() { Title = "Cloud Route Tech share", TitleAr = "حصة شركة مسار السحاب", Subtitle = "585 JOD", SubtitleAr = "585 د.أ", Detail = "500 JOD", DetailAr = "500 د.أ" },
                new() { Title = "Station share of split", TitleAr = "حصة المحطة من التوزيع", Subtitle = "315 JOD", SubtitleAr = "315 د.أ", Detail = "500 JOD", DetailAr = "500 د.أ" },
                new() { Title = "Left for the station after water & electricity", TitleAr = "المتبقي للمحطة بعد المياه والكهرباء", Subtitle = "315 JOD", SubtitleAr = "315 د.أ", Detail = "400 JOD", DetailAr = "400 د.أ", Flag = true },
            ]),

        new("partners.join", "partners", "Join box points", "نقاط صندوق الانضمام",
            [ItemTitle],
            1, 8,
            [
                S("A local Jordanian product", "منتج أردني محلي"),
                S("A new service for your site", "خدمة جديدة لموقعك"),
                S("Extra income, no machine purchase", "دخل إضافي دون شراء الماكينة"),
                S("Full oversight with the smart system", "رقابة كاملة عبر النظام الذكي"),
                S("Maintenance and support", "صيانة ودعم فني"),
                S("A network that keeps growing", "شبكة تتوسع باستمرار"),
            ]),

        // Not in the design template. Search engines and AI assistants quote questions and answers
        // directly, so each answer starts with the answer itself. Facts only from the rest of the page.
        new(FaqList, FaqSection, "Questions and answers", "الأسئلة والأجوبة",
            [
                F(SiteListField.Title, "Question", "السؤال", 200),
                F(SiteListField.Subtitle, "Answer ({stations} and {governorates} fill in the counts)", "الإجابة ({stations} و{governorates} تُستبدل بالأعداد)", 800),
            ],
            0, 20,
            [
                new()
                {
                    Title = "What is WASH ME?", TitleAr = "ما هي ماكينة اغسلني؟",
                    Subtitle = "WASH ME (اغسلني) is a self-service car wash machine, manufactured and developed in Jordan by Cloud Route Tech. It offers a water wash, a soap wash and interior vacuum cleaning, with coin payment and a digital screen that shows your usage time.",
                    SubtitleAr = "اغسلني (WASH ME) ماكينة غسيل سيارات ذاتية الخدمة، تصنّعها وتطوّرها شركة مسار السحاب في الأردن. توفر الغسيل بالماء والغسيل بالصابون والتنظيف الداخلي بالمكنسة، مع الدفع بالعملات المعدنية وشاشة رقمية تعرض مدة الاستخدام.",
                },
                new()
                {
                    Title = "How do I wash my car with WASH ME?", TitleAr = "كيف أغسل سيارتي بماكينة اغسلني؟",
                    Subtitle = "In four steps: choose a service on the control panel, pay with coins, start washing with the dedicated tools, and follow your remaining time on the digital screen.",
                    SubtitleAr = "بأربع خطوات: اختر الخدمة من لوحة التحكم، ادفع بالعملات المعدنية، ابدأ الغسيل بالأدوات المخصصة، وتابع الوقت المتبقي على الشاشة الرقمية.",
                },
                new()
                {
                    Title = "How much does a wash cost?", TitleAr = "كم سعر الغسيل؟",
                    Subtitle = "A water wash, a soap wash and interior vacuum cleaning cost 0.50 JOD each, and an additional water wash costs 0.25 JOD.",
                    SubtitleAr = "الغسيل بالماء والغسيل بالصابون والتنظيف الداخلي بالمكنسة بسعر 0.50 دينار لكل خدمة، والخيار الإضافي للغسيل بالماء بسعر 0.25 دينار.",
                },
                new()
                {
                    Title = "Where can I find a WASH ME machine?", TitleAr = "أين أجد ماكينة اغسلني؟",
                    Subtitle = "At {stations} fuel and EV charging stations in {governorates} governorates of Jordan, and the network keeps growing. The station list on this page shows each location with directions.",
                    SubtitleAr = "في {stations} محطات وقود وشحن كهربائي في {governorates} محافظات في الأردن، والشبكة تتوسع باستمرار. تجد في قائمة المحطات على هذه الصفحة موقع كل محطة مع الاتجاهات.",
                },
                new()
                {
                    Title = "Is WASH ME open 24 hours?", TitleAr = "هل ماكينات اغسلني متاحة على مدار الساعة؟",
                    Subtitle = "Yes. WASH ME machines are self-service and available 24/7, unless a station lists different hours.",
                    SubtitleAr = "نعم. ماكينات اغسلني تعمل بنظام الخدمة الذاتية ومتاحة على مدار الساعة 24/7، ما لم تُذكر ساعات مختلفة للمحطة.",
                },
                new()
                {
                    Title = "How can my station get a WASH ME machine?", TitleAr = "كيف أضيف ماكينة اغسلني إلى محطتي؟",
                    Subtitle = "Through a partnership with Cloud Route Tech: you provide the location, and we supply, install, run and maintain the machine, with no purchase cost for you. Revenue is shared under one of two options, 65/35 or 50/50, set in a written contract. Send a partnership request through the contact form or call us.",
                    SubtitleAr = "من خلال الشراكة مع مسار السحاب: أنت توفر الموقع، ونحن نوفر الماكينة ونركّبها ونشغّلها ونتولى صيانتها دون تكلفة شراء عليك. تُوزَّع الإيرادات وفق أحد خيارين، 65/35 أو 50/50، يحددهما عقد مكتوب. أرسل طلب شراكة من نموذج التواصل أو اتصل بنا.",
                },
                new()
                {
                    Title = "What does a partner station need to provide?", TitleAr = "ما الذي توفره المحطة الشريكة؟",
                    Subtitle = "A suitable spot to install the machine, a water line connected to it, and the electricity supply needed to run it. Cloud Route Tech provides the machine, installation, performance monitoring, maintenance and technical support.",
                    SubtitleAr = "موقعاً مناسباً لتركيب الماكينة، وخط مياه موصولاً بها، ومصدر الكهرباء اللازم لتشغيلها. وتتولى مسار السحاب توفير الماكينة وتركيبها ومتابعة أدائها وصيانتها والدعم الفني.",
                },
                new()
                {
                    Title = "Who makes WASH ME?", TitleAr = "من يصنع ماكينة اغسلني؟",
                    Subtitle = "Cloud Route Tech (Masar Al-Sahab Self-Service Machines), a Jordanian company launched in April 2026 that manufactures, develops and distributes self-service car wash machines for fuel stations and EV charging stations.",
                    SubtitleAr = "شركة مسار السحاب لماكينات البيع الذاتي (Cloud Route Tech)، شركة أردنية انطلقت في نيسان 2026، متخصصة في تصنيع وتطوير وتوزيع ماكينات غسيل السيارات ذاتية الخدمة لمحطات الوقود ومحطات الشحن الكهربائي.",
                },
            ]),

        new("contact.topics", "contact", "Form topics", "مواضيع النموذج",
            [F(SiteListField.Title, "Topic", "الموضوع", 100)],
            1, 8,
            [
                S("Partnership / a machine for my station", "شراكة / إضافة ماكينة لمحطتي"),
                S("General question", "استفسار عام"),
                S("Feedback about a station", "ملاحظة عن محطة"),
            ]),
    ];
}
