/* FocusFlow Bilingual (EN / AR) + RTL/LTR engine with dynamic DOM observer. */
(function () {
  "use strict";

  var DICT = {
    "Add your first task to get your day moving.": "أضف أول مهمة لتبدأ يومك.",
    "You are all caught up. Enjoy it, or plan something small.": "أنجزت كل شيء. استمتع، أو خطط لشيء صغير.",
    "Set a daily goal": "حدد هدفاً يومياً",
    "Needs your attention": "تحتاج إلى انتباهك",
    "All caught up": "كل شيء منجز",
    "Personal best": "أفضل رقم لك",
    "Finish a task today": "أنجز مهمة اليوم",
    "Same as the 7 days before": "مثل الأيام السبعة السابقة",
    "No tasks were due in 14 days": "لا مهام مستحقة خلال 14 يوماً",
    "of tasks due in 14 days": "من المهام المستحقة خلال 14 يوماً",
    // Slack-style shell, workspace and dashboard
    "Search Focus Flow": "ابحث في Focus Flow",
    "Search this team": "ابحث في هذا الفريق",
    "Jump to a team, person or page…": "انتقل إلى فريق أو شخص أو صفحة…",
    "Home": "الرئيسية",
    "DMs": "الرسائل",
    "Activity": "النشاط",
    "My tasks": "مهامي",
    "Focus sessions": "جلسات التركيز",
    "Friends & requests": "الأصدقاء والطلبات",
    "Direct messages": "الرسائل المباشرة",
    "Add friend by ID": "إضافة صديق بالمعرّف",
    "Create a team": "إنشاء فريق",
    "Join a team": "الانضمام إلى فريق",
    "Team home": "الصفحة الرئيسية للفريق",
    "Threads": "المحادثات الفرعية",
    "Start focus session": "ابدأ جلسة تركيز",
    "Join live session": "انضم إلى الجلسة المباشرة",
    "Shared tasks & settings": "المهام المشتركة والإعدادات",
    "Channels": "القنوات",
    "Add channel": "إضافة قناة",
    "Add section": "إضافة قسم",
    "Add people": "إضافة أشخاص",
    "Your ID": "معرّفك",
    "Copy ID": "نسخ المعرّف",
    "Copy friend link": "نسخ رابط الصداقة",
    "Copy my user ID": "نسخ معرّف حسابي",
    "Copy my friend link": "نسخ رابط الصداقة الخاص بي",
    "Send friend request": "إرسال طلب صداقة",
    "Send request": "إرسال الطلب",
    "Friend ✓": "صديق ✓",
    "Pending": "قيد الانتظار",
    "＋ Add": "＋ إضافة",
    "Log out": "تسجيل الخروج",
    "Profile & preferences": "الملف الشخصي والتفضيلات",
    "Good morning": "صباح الخير",
    "Working late": "سهرة عمل",
    "Good afternoon": "مساء الخير",
    "Good evening": "مساء الخير",
    "Do first": "افعلها أولاً",
    "Schedule": "جدولها",
    "Delegate": "فوّضها",
    "Eliminate": "احذفها",
    "Important · Urgent": "مهم · عاجل",
    "Important · Not urgent": "مهم · غير عاجل",
    "Not important · Urgent": "غير مهم · عاجل",
    "Not important · Not urgent": "غير مهم · غير عاجل",
    "Nothing left to plan": "لا شيء متبقٍ للتخطيط",
    "Nothing here.": "لا شيء هنا.",
    "Add a task above and it will land in the right quadrant.": "أضف مهمة أعلاه وستظهر في الربع المناسب.",
    "This week": "هذا الأسبوع",
    "People": "الأشخاص",
    "Get started": "ابدأ من هنا",
    "Open tasks": "المهام المفتوحة",
    "Overdue": "متأخرة",
    "Day streak": "أيام متتالية",
    "On-time rate": "نسبة الالتزام بالموعد",
    "Today": "اليوم",
    "Tomorrow": "غدًا",
    "Team room": "غرفة الفريق",
    "Leaderboard": "لوحة الصدارة",
    "Shared tasks": "المهام المشتركة",
    "Start a focus session": "ابدأ جلسة تركيز",
    "Huddle": "مكالمة صوتية",
    // Navigation & Sections
    "Overview": "نظرة عامة",
    "Users": "المستخدمون",
    "Teams": "الفرق",
    "Reports": "البلاغات",
    "Warnings": "التحذيرات",
    "Restrictions": "القيود والحظر",
    "Appeals": "التظلمات",
    "Analytics": "التحليلات",
    "Audience": "الجمهور والمواقع",
    "Audience & locations": "الجمهور والمواقع",
    "← Admin console": "← لوحة الإدارة",
    "Performance": "الأداء",
    "Activity log": "سجل النشاط",
    "System health": "صحة النظام",
    "Settings": "الإعدادات",
    "Dashboard": "لوحة التحكم",
    "Tasks": "المهام",
    "Library": "المكتبة",
    "Profile": "الملف الشخصي",
    "Admin": "الإدارة",
    "Back to workspace": "العودة لمساحة العمل",

    // Sidebar groups & Eyebrows
    "Workspace": "مساحة العمل",
    "Trust & safety": "الثقة والأمان",
    "Intelligence": "الذكاء والتحليلات",
    "System": "النظام",
    "Operations": "العمليات",
    "Admin console": "لوحة الإدارة",
    "Account management": "إدارة الحسابات",
    "Audience intelligence": "تحليلات الجمهور",
    "AUDIENCE INTELLIGENCE": "تحليلات الجمهور",

    // Audience page
    "Where the web is opened": "أماكن فتح التطبيق حول العالم",
    "Real page openings resolved from public IP addresses. Private and local addresses are grouped as Local network; addresses that cannot be resolved stay Unknown. No country data is fabricated.": "زيارات حقيقية يتم تحديدها من عناوين IP العامة. العناوين المحلية تُجمع كشبكة محلية، ولا يتم تلفيق أي بيانات جغرافية.",
    "From": "من",
    "To": "إلى",
    "Apply range": "تطبيق النطاق",
    "Page visits": "زيارات الصفحات",
    "PAGE VISITS": "زيارات الصفحات",
    "Recorded in the selected range": "مسجلة في النطاق المحدد",
    "Unique visitors": "الزوار الفريدون",
    "UNIQUE VISITORS": "الزوار الفريدون",
    "Distinct hashed IPs": "عناوين IP مميزة مشفرة",
    "Countries reached": "الدول التي تم الوصول منها",
    "COUNTRIES REACHED": "الدول التي تم الوصول منها",
    "Resolved country names": "أسماء الدول المحددة",
    "Latest visit": "أحدث زيارة",
    "LATEST VISIT": "أحدث زيارة",
    "Browser page opening": "فتح صفحة من المتصفح",
    "Countries": "الدول",
    "Visitors and registered users by resolved country.": "الزوار والمستخدمون المسجلون حسب الدولة.",
    "Devices": "الأجهزة",
    "Page visits by device class.": "زيارات الصفحات حسب نوع الجهاز.",
    "Browsers": "المتصفحات",
    "Page visits by browser family.": "زيارات الصفحات حسب المتصفح.",
    "Recent page openings": "أحدث الزيارات",
    "Latest tracked visits with resolved city and device.": "أحدث الزيارات المسجلة مع المدينة والجهاز.",
    "Newest first": "الأحدث أولاً",
    "Local network": "الشبكة المحلية",
    "Signed in": "مسجل دخول",
    "Guest": "زائر",
    "Desktop": "كمبيوتر",
    "Mobile": "هاتف",

    // Overview KPIs & Cards
    "Total users": "إجمالي المستخدمين",
    "TOTAL USERS": "إجمالي المستخدمين",
    "Active sessions": "الجلسات النشطة",
    "ACTIVE SESSIONS": "الجلسات النشطة",
    "Live focus sessions": "جلسات تركيز نشطة",
    "Pending reports": "بلاغات معلقة",
    "PENDING REPORTS": "بلاغات معلقة",
    "Study hours": "ساعات الدراسة",
    "STUDY HOURS": "ساعات الدراسة",
    "Active warnings": "التحذيرات النشطة",
    "ACTIVE WARNINGS": "التحذيرات النشطة",
    "Account & community health": "صحة الحسابات والمجتمع",
    "User status distribution and 30-day growth.": "توزيع حالات المستخدمين ونمو آخر 30 يوماً.",
    "Teams & safety health": "صحة الفرق والأمان",
    "Community spaces, live sessions and moderation load.": "مساحات الفرق والجلسات الحية وحمل الإشراف.",
    "Active account ratio": "نسبة الحسابات النشطة",
    "Healthy teams ratio": "نسبة الفرق السليمة",
    "Active members": "أعضاء نشطون",
    "Admins": "المسؤولون",
    "Suspended": "موقوف",
    "Banned": "محظور",
    "Active": "نشط",
    "Active teams": "فرق نشطة",
    "Locked": "مقفول",
    "Locked teams": "فرق مقفولة",
    "Queue clear": "الطابور فارغ",
    "Quick insights": "ملاحظات سريعة",
    "Live operational signals computed from current platform metrics.": "إشارات تشغيلية حيّة محسوبة من بيانات المنصة الفعلية.",
    "Growth & activity pulse": "نبض النمو والنشاط",
    "Registrations vs platform activity over the last 30 days.": "التسجيلات الجديدة مقارنة بنشاط المنصة خلال 30 يوماً.",
    "Top 10 countries": "أعلى 10 دول",
    "Registered & visiting audience by country.": "الجمهور المسجل والزوار حسب الدولة.",
    "Feature adoption & devices": "استخدام الميزات والأجهزة",
    "Platform feature usage and visitor device mix.": "استخدام ميزات المنصة وتوزيع الأجهزة.",
    "Platform & safety flow": "مخطط تدفق المنصة والأمان",
    "Live user journey from onboarding to focus & moderation.": "رحلة المستخدم الحية من التسجيل للتركيز والإشراف.",
    "Peak load & traffic hours (24h UTC)": "ساعات الذروة والضغط (24 ساعة UTC)",
    "Hourly distribution of real visits, sessions, tasks, messages and logins.": "التوزيع الساعي للزيارات والجلسات والمهام والرسائل وتسجيلات الدخول.",
    "Moderation queue": "طابور المراجعة",
    "Reports that need a decision.": "بلاغات تحتاج إلى قرار.",
    "Platform pulse": "نبض المنصة",
    "Live account and community totals.": "إجماليات الحسابات والمجتمع الحية.",
    "Recent admin activity": "أحدث نشاط إداري",
    "Immutable audit trail of privileged actions.": "سجل تدقيق غير قابل للتعديل لإجراءات الإدارة.",
    "Open queue": "فتح الطابور",
    "Deep analytics": "تحليلات متقدمة",
    "Audience map": "خريطة الجمهور",
    "View all": "عرض الكل",
    "The moderation queue is clear.": "طابور المراجعة فارغ حالياً.",
    "Active users": "مستخدمون نشطون",
    "Tasks open": "مهام مفتوحة",
    "Tasks done": "مهام منجزة",
    "Total tasks": "إجمالي المهام",
    "Messages": "الرسائل",
    "New · 30d": "جديد · 30 يوم",

    // Table Headers
    "User": "المستخدم",
    "Role": "الدور",
    "Status": "الحالة",
    "Joined": "تاريخ الانضمام",
    "Team": "الفريق",
    "Owner": "المالك",
    "Members": "الأعضاء",
    "Created": "تاريخ الإنشاء",
    "When": "الوقت",
    "Administrator": "المسؤول",
    "Action": "الإجراء",
    "Target": "الهدف",
    "Details": "التفاصيل",
    "Country": "الدولة",
    "City": "المدينة",
    "Page": "الصفحة",
    "Device": "الجهاز",
    "Browser": "المتصفح",
    "Endpoint": "المسار",
    "Method": "الطريقة",
    "Requests": "الطلبات",
    "Avg": "المتوسط",
    "Errors": "الأخطاء",
    "Score": "النتيجة",
    "Mode": "الوضع",

    // Performance & Settings
    "Live speed & health check": "فحص السرعة والصحة المباشر",
    "Run a real-time probe measuring DB latency, API P95, and error rate.": "تشغيل فحص مباشر لقياس زمن قاعدة البيانات وAPI ونسبة الأخطاء.",
    "Analyze now": "تحليل الآن",
    "Previous check results": "النتائج السابقة",
    "Real measured probes retained in memory for this runtime.": "قياسات فعلية محفوظة في الذاكرة لهذه الجلسة.",
    "Uptime": "مدة التشغيل",
    "Requests / min": "الطلبات / دقيقة",
    "P50 latency": "الوسيط P50",
    "P95 latency": "زمن P95",
    "P99 latency": "زمن P99",
    "Error rate": "نسبة الأخطاء",
    "Request volume": "حجم الطلبات",
    "Last 30 minutes, per minute.": "آخر 30 دقيقة، لكل دقيقة.",
    "Runtime": "بيئة التشغيل",
    "Application process metrics.": "مؤشرات عملية التطبيق.",
    "Process memory": "ذاكرة العملية",
    "Threads": "المسارات (Threads)",
    "Total requests": "إجمالي الطلبات",
    "Samples retained": "العينات المحفوظة",
    "Database": "قاعدة البيانات",
    "Availability and instrumentation.": "التوافر والقياس.",
    "Infrastructure": "البنية التحتية",
    "Host and exporter status.": "حالة الخادم والموارد.",
    "Slowest endpoints": "أبطأ المسارات",
    "Average response time.": "متوسط زمن الاستجابة.",
    "Most called": "الأكثر طلباً",
    "Traffic by endpoint.": "حركة المرور حسب المسار.",
    "Console appearance": "مظهر لوحة التحكم",
    "Switch between Obsidian Dark and FocusFlow Light mode (persisted in SQL Server).": "التبديل بين الوضع الداكن والفاتح (محفوظ في قاعدة البيانات).",
    "Active theme": "الوضع النشط",
    "Primary": "اللون الأساسي",
    "Accent": "اللون المساعد",
    "Updated": "آخر تحديث",
    "Platform configuration": "إعدادات المنصة",
    "Live settings persisted in SQL Server and enforced across the platform.": "إعدادات حية محفوظة في SQL Server ومطبقة على المنصة.",
    "Admin theme": "وضع الإدارة",
    "Week starts on": "بداية الأسبوع",
    "Max upload (MB)": "أقصى حجم رفع (MB)",
    "Focus (min)": "مدة التركيز (دقيقة)",
    "Break (min)": "مدة الراحة (دقيقة)",
    "Long break (min)": "الراحة الطويلة (دقيقة)",
    "Ban threshold (warnings)": "حد الحظر (تحذيرات)",
    "Allow public user registration (/register)": "السماح بالتسجيل العام (/register)",
    "Maintenance mode": "وضع الصيانة",
    "Audit reason (optional)": "سبب التعديل (اختياري)",
    "Save settings": "حفظ الإعدادات",
    "New account": "حساب جديد",
    "New team": "فريق جديد",
    "Manage": "إدارة",
    "Filter": "تصفية",
    "Run check": "تشغيل الفحص",
    "Application health": "صحة التطبيق",
    "Live check against the database.": "فحص حي مقابل قاعدة البيانات.",
    "Service map": "خريطة الخدمات",
    "Components used by the admin console.": "المكونات المستخدمة في لوحة الإدارة.",
    "Performance health": "صحة الأداء",
    "Runtime status and instrumentation coverage.": "حالة التشغيل وتغطية القياس.",
    "Operational": "يعمل بكفاءة",
    "Available": "متاح",
    "Unavailable": "غير متاح",
    "Healthy": "سليم",

    // User App
    "Personal Tasks": "المهام الشخصية",
    "Team Chat": "دردشة الفرق",
    "Team Tasks": "مهام الفرق",
    "Study Sessions": "جلسات الدراسة",
    "Library Items": "ملفات المكتبة",
    "Goals": "الأهداف",
    "Live sessions": "جلسات حية",
    "Start Focus": "بدء التركيز",
    "Add task": "إضافة مهمة",
    "New task": "مهمة جديدة",
    "Priority": "الأولوية",
    "Category": "الفئة",
    "Due date": "تاريخ الاستحقاق",
    "Today": "اليوم",
    "Upcoming": "القادمة",
    "Done": "منجزة",
    "All": "الكل",
    "Edit": "تعديل",
    "Delete": "حذف",
    "Create Team": "إنشاء فريق",
    "Join a Team": "انضمام لفريق",
    "Cancel": "إلغاء",
    "Previous": "السابق",
    "Next": "التالي",

    // Warnings, Appeals, Restrictions, Analytics & Health
    "VIOLATION": "المخالفة",
    "TYPE": "النوع",
    "REASON": "السبب",
    "ISSUED BY": "صدر بواسطة",
    "No warnings found.": "لا توجد تحذيرات.",
    "No appeals found.": "لا توجد تظلمات.",
    "No restrictions found.": "لا توجد قيود.",
    "All warnings": "كل التحذيرات",
    "All appeals": "كل التظلمات",
    "All roles": "كل الأدوار",
    "All statuses": "كل الحالات",
    "All teams": "كل الفرق",
    "All targets": "كل الأهداف",
    "Search name or email": "ابحث بالاسم أو البريد",
    "Search team or owner": "ابحث باسم الفريق أو المالك",
    "Search user, email, reason": "ابحث بالمستخدم أو البريد أو السبب",
    "Search action, target, admin": "ابحث بالإجراء أو الهدف أو المسؤول",
    "User ID for deep dive": "معرّف المستخدم للتحليل",
    "Team ID": "معرّف الفريق",
    "User analytics": "تحليلات المستخدم",
    "Team analytics": "تحليلات الفريق",
    "Active users · 7d": "نشطون · 7 أيام",
    "New registrations · 30d": "تسجيلات جديدة · 30 يوم",
    "Last active or login": "آخر نشاط أو دخول",
    "Account creation": "إنشاء الحسابات",
    "All time": "كل الأوقات",
    "Registrations": "التسجيلات",
    "New accounts over the selected range.": "الحسابات الجديدة خلال النطاق المحدد.",
    "Activity": "النشاط",
    "Tasks, messages, sessions and logins.": "المهام والرسائل والجلسات والدخول.",
    "Feature usage": "استخدام الميزات",
    "Adoption across the platform.": "الاستخدام عبر المنصة.",
    "Audience insights": "رؤى الجمهور",
    "Device, browser and geography.": "الأجهزة والمتصفحات والمواقع.",
    "Open locations": "فتح المواقع",
    "Visitors by country": "الزوار حسب الدولة",
    "Distinct hashed visitors in the selected range.": "الزوار الفريدون في النطاق المحدد.",
    "Recent visitor locations": "أحدث مواقع الزوار",
    "Latest resolved page openings.": "أحدث الزيارات المحددة.",
    "Full table": "الجدول الكامل",
    "Click “Analyze now” to run your first probe.": "اضغط «تحليل الآن» لتشغيل أول فحص.",
    "Application": "التطبيق",
    "Checked": "وقت الفحص",
    "Detail": "التفاصيل",
    "responding": "يستجيب",
    "reachable": "متصل",
    "No issues reported.": "لا توجد مشاكل.",
    "Database availability": "توافر قاعدة البيانات",
    "Query execution time": "زمن تنفيذ الاستعلام",
    "Slow queries": "الاستعلامات البطيئة",
    "Failed connections": "الاتصالات الفاشلة",
    "Connection pool metrics": "مقاييس تجمع الاتصالات",
    "Transaction failures": "إخفاقات المعاملات",
    "Application uptime": "مدة تشغيل التطبيق",
    "CPU usage": "استهلاك المعالج",
    "Disk usage": "استهلاك القرص",
    "Network traffic": "حركة الشبكة",
    "Health check status": "حالة الفحص الصحي",
    "Admin API": "واجهة الإدارة",
    "Request metrics": "مقاييس الطلبات",
    "Audit trail": "سجل التدقيق",
    "Moderation engine": "محرك الإشراف",
    "CDN charts": "مكتبات الرسوم",
    "Geolocation": "تحديد الموقع",
    "Optional": "اختياري",
    "Persistent": "مستمر",
    "In-process": "داخل العملية",
    "Authenticated": "مصادق عليه",
    "Violation": "المخالفة",
    "Type": "النوع",
    "Reason": "السبب",
    "Issued by": "صدر بواسطة",
    "Reviewed by": "راجعه",
    "Reporter": "المُبلّغ",
    "Reported": "المُبلّغ عنه",
    "Expires": "ينتهي في",
    "Report": "البلاغ",
    "Pending": "معلق",
    "Under review": "قيد المراجعة",
    "Escalated": "مصعّد",
    "Resolved": "تم الحل",
    "Dismissed": "مرفوض",
    "Approved": "مقبول",
    "Rejected": "مرفوض",
    "Oldest first": "الأقدم أولاً",
    "Name A–Z": "الاسم أ–ي",
    "Recently active": "النشطون مؤخراً",
    "Filter action prefix": "تصفية ببادئة الإجراء",
    "Search reporter, target, team": "ابحث بالمُبلّغ أو الهدف أو الفريق",

    // Admin User / Team / Report Modals & Drawers
    "Strikes": "المخالفات",
    "Study": "الدراسة",
    "Completed tasks": "المهام المكتملة",
    "Pending tasks": "المهام المعلقة",
    "Active days": "أيام النشاط",
    "Last login": "آخر تسجيل دخول",
    "Last active": "آخر نشاط",
    "Email": "البريد الإلكتروني",
    "Verified": "موثّق",
    "Not verified": "غير موثّق",
    "Promote to admin": "ترقية لمسؤول",
    "Demote to user": "إلغاء صلاحية المسؤول",
    "Suspend account": "إيقاف الحساب مؤقتاً",
    "Unsuspend account": "إلغاء إيقاف الحساب",
    "Ban account": "حظر الحساب",
    "Unban account": "رفع الحظر",
    "Delete / anonymize": "حذف / إخفاء الهوية",
    "Open user analytics": "فتح تحليلات المستخدم",
    "Promote to administrator?": "ترقية إلى مسؤول؟",
    "Remove administrator role?": "إزالة صلاحية المسؤول؟",
    "Promote": "ترقية",
    "Demote": "تخفيض الصلاحية",
    "Ownerless": "بدون مالك",
    "Unlock team": "فك قفل الفريق",
    "Lock team": "قفل الفريق",
    "Edit team": "تعديل الفريق",
    "Transfer ownership": "نقل الملكية",
    "Delete team": "حذف الفريق",
    "Issue warning": "إصدار تحذير",
    "Dismiss": "تجاهل",
    "Dismiss pending request": "تجاهل الطلب المعلق",
    "Resolve": "حل البلاغ",
    "No messages": "لا توجد رسائل",
    "No teams": "لا توجد فرق",
    "Recent warnings": "التحذيرات الأخيرة",
    "Team memberships": "عضويات الفرق",
    "Audit history": "سجل التدقيق",
    "Actions": "الإجراءات",
    "Open": "مفتوح",
    "InviteOnly": "بدعوة فقط",
    "Private": "خاص",
    "Closed": "مغلق",
    "Expired": "منتهي",
    "Member": "عضو",
    "Moderator": "مشرف",
    "Explain the suspension": "اشرح سبب الإيقاف",
    "Suspend": "إيقاف",
    "Explain the ban. Owned teams will transfer automatically.": "اشرح سبب الحظر. سيتم نقل ملكية الفرق تلقائياً.",
    "Ban": "حظر",
    "Why is this account being restored?": "لماذا يتم استعادة هذا الحساب؟",
    "Restore": "استعادة",
    "Restore account": "استعادة الحساب",
    "Required for the audit trail": "مطلوب لسجل التدقيق",
    "Deletion anonymizes the account and preserves moderation evidence, reports and audit history.": "الحذف يخفي هوية الحساب ويحفظ أدلة الإشراف والبلاغات وسجل التدقيق.",
    "Delete account": "حذف الحساب",
    "At least 8 characters": "8 أحرف على الأقل",
    "Create account": "إنشاء حساب",
    "Create": "إنشاء",
    "Lock reason:": "سبب القفل:",
    "Study squad": "مجموعة المذاكرة",
    "Paste active user ID": "الصق معرّف المستخدم النشط",
    "Pomodoro": "بومودورو",
    "Normal": "عادي",
    "Create team": "إنشاء فريق",
    "Reason for updating team settings": "سبب تحديث إعدادات الفريق",
    "Save changes": "حفظ التغييرات",
    "Why is this user being added?": "لماذا يتم إضافة هذا المستخدم؟",
    "Add member": "إضافة عضو",
    "Reason for removing this member": "سبب إزالة هذا العضو",
    "Remove member": "إزالة عضو",
    "Explain the ownership transfer": "اشرح سبب نقل الملكية",
    "Transfer": "نقل الملكية",
    "Team messages and tasks will be removed. Reports keep their history but lose the team reference.": "سيتم حذف رسائل ومهام الفريق. تحتفظ البلاغات بسجلها بدون مرجع الفريق.",
    "Reported message": "الرسالة المُبلّغ عنها",
    "Message context": "سياق الرسالة",
    "Moderation actions": "إجراءات الإشراف",
    "Recorded in the audit log": "يُسجّل في سجل التدقيق",
    "Confirm:": "تأكيد:",
    "Apply action": "تطبيق الإجراء",
    "Why is this warning being cancelled?": "لماذا يتم إلغاء هذا التحذير؟",
    "Cancel warning": "إلغاء التحذير",
    "Decide": "اتخاذ قرار",
    "Approve · reverse the penalty": "قبول · إلغاء العقوبة",
    "Reject · keep the penalty": "رفض · الإبقاء على العقوبة",
    "Explain the decision": "اشرح القرار",
    "Submit decision": "إرسال القرار",
    "Usage": "الاستخدام",
    "Visitors": "الزوار",
    "Visits": "الزيارات",
    "No page visits recorded yet.": "لم تُسجل زيارات صفحات بعد.",
    "Study minutes": "دقائق الدراسة",
    "Completed": "مكتمل",
    "Health": "الصحة",
    "Chart library loading or offline.": "مكتبة الرسوم البيانية قيد التحميل أو غير متصلة.",
    "No trend samples yet.": "لا توجد عينات اتجاه بعد.",
    "No country visits recorded yet. Browse pages to populate GeoIP stats.": "لم تُسجل زيارات دول بعد. تصفح الصفحات لملء إحصائيات المواقع.",
    "No feature usage data yet.": "لا توجد بيانات استخدام ميزات بعد.",
    "No hourly traffic recorded yet.": "لم يُسجل نشاط ساعي بعد.",

    // Main App Modals, Drawers, Dropdowns & Notifications
    "Switch language": "تغيير اللغة",
    "Toggle Light / Dark mode": "تبديل الوضع الفاتح / الداكن",
    "Log out": "تسجيل الخروج",
    "Notifications": "الإشعارات",
    "Mark all as read": "تحديد الكل كمقروء",
    "You have no notifications yet.": "لا توجد إشعارات حتى الآن.",
    "Enter session": "دخول الجلسة",
    "Go to Teams": "الذهاب إلى الفرق",
    "Add a task": "إضافة مهمة",
    "Due": "الموعد",
    "Overdue": "متأخرة",
    "Edit goals": "تعديل الأهداف",
    "Save goals": "حفظ الأهداف",
    "Everything done. Nice work.": "تم إنجاز كل شيء. عمل رائع.",
    "You cleared your focus box": "أنهيت صندوق التركيز الخاص بك",
    "Add a little more, wrap up the session, or take the win and head back.": "أضف المزيد، أو أنهِ الجلسة، أو احتفل بالإنجاز وعد للوحة التحكم.",
    "Add more tasks": "إضافة مهام أخرى",
    "Back to dashboard": "العودة للوحة التحكم",
    "Finish session": "إنهاء الجلسة",
    "Session complete": "اكتملت الجلسة",
    "Tasks completed in this session.": "المهام المكتملة في هذه الجلسة.",
    "Open tasks": "المهام المفتوحة",
    "End this session?": "إنهاء هذه الجلسة؟",
    "Your completed tasks will be saved and goals will update. This cannot be undone.": "سيتم حفظ مهامك المكتملة وتحديث الأهداف. لا يمكن التراجع عن ذلك.",
    "End session": "إنهاء الجلسة",
    "Go to tasks": "الذهاب إلى المهام",
    "Add item": "إضافة عنصر",
    "Download": "تحميل",
    "Rename": "إعادة تسمية",
    "Rename item": "إعادة تسمية العنصر",
    "Save name": "حفظ الاسم",
    "Delete this item?": "حذف هذا العنصر؟",
    "Delete item": "حذف العنصر",
    "e.g. Week 4 lecture notes": "مثال: ملخص محاضرة الأسبوع الرابع",
    "Preparing upload…": "جارٍ تجهيز الرفع…",
    "Click to choose a file": "اضغط لاختيار ملف",
    "File": "ملف",
    "Add to library": "إضافة للمكتبة",
    "Upload item": "رفع عنصر",
    "This is permanent.": "هذا الإجراء نهائي.",
    "Delete your account?": "حذف حسابك؟",
    "Host": "المضيف",
    "Add to your box": "إضافة إلى صندوقك",
    "Add": "إضافة",
    "No shared tasks yet. Add one below.": "لا توجد مهام مشتركة بعد. أضف واحدة بالأسفل.",
    "Delete shared task?": "حذف المهمة المشتركة؟",
    "No messages yet. Say hello.": "لا توجد رسائل بعد. قل مرحباً.",
    "Session results": "نتائج الجلسة",
    "Tasks completed in this session. The team leaderboard has been updated.": "المهام المكتملة في هذه الجلسة. تم تحديث لوحة متصدري الفريق.",
    "Close this session?": "إغلاق هذه الجلسة؟",
    "Results will be calculated, ranks assigned, and the team leaderboard updated. This cannot be undone.": "سيتم حساب النتائج وتحديد المراكز وتحديث لوحة المتصدرين. لا يمكن التراجع عن ذلك.",
    "Close session": "إغلاق الجلسة",
    "Leave this session?": "مغادرة هذه الجلسة؟",
    "The session keeps running for everyone else. You can re-enter from the team room.": "ستبقى الجلسة مستمرة للبقية. يمكنك العودة من غرفة الفريق.",
    "Leave session": "مغادرة الجلسة",
    "Delete task?": "حذف المهمة؟",
    "Delete task": "حذف المهمة",
    "Edit task": "تعديل المهمة",
    "Start a focus session": "بدء جلسة تركيز",
    "Start focus": "ابدأ التركيز",
    "you": "أنت",
    "Owner controls": "تحكم المالك",
    "Copy link": "نسخ الرابط",
    "Access": "الوصول",
    "Pending requests": "الطلبات المعلقة",
    "No pending requests.": "لا توجد طلبات معلقة.",
    "Accept": "قبول",
    "Reject": "رفض",
    "Edit shared task": "تعديل المهمة المشتركة",
    "Save": "حفظ",
    "No messages yet. Say hello to your team.": "لا توجد رسائل بعد. قل مرحباً لفريقك.",
    "Details (optional)": "التفاصيل (اختياري)",
    "Describe why you are reporting this": "اشرح سبب الإبلاغ",
    "Submit report": "إرسال البلاغ",
    "Review requests": "مراجعة الطلبات",
    "Leave this team?": "مغادرة هذا الفريق؟",
    "Leave team": "مغادرة الفريق",
    "Request sent — waiting for the owner.": "تم إرسال الطلب — بانتظار موافقة المالك.",
    "● Session running": "● جلسة نشطة الآن",
    "Enter Team Room": "دخول غرفة الفريق",
    "Create a Team": "إنشاء فريق",
    "e.g. Calculus Crew": "مثال: فريق التفاضل",
    "Study mode": "وضع الدراسة",
    "Create a team": "إنشاء فريق",
    "Search by team name": "ابحث باسم الفريق",
    "Search": "بحث",
    "Paste an invite link or token": "الصق رابط أو رمز الدعوة",
    "Join team": "انضمام للفريق",
    "Open teams add you immediately. Closed teams send a request to the owner.": "الفرق المفتوحة تضيفك فوراً. الفرق المغلقة ترسل طلباً للمالك.",
    "Search by name": "البحث بالاسم",
    "Use invite link": "استخدام رابط الدعوة",
    "Join a team": "الانضمام إلى فريق",
    "Team invite": "دعوة فريق",
    "Not now": "ليس الآن",
    "Could not load this": "تعذّر تحميل هذا القسم",
    "Try again": "إعادة المحاولة",

    // Admin Overview, Charts, Dropdowns & System
    "Trust & safety": "الثقة والأمان",
    "Light": "فاتح",
    "Dark": "داكن",
    "Checking": "جارٍ الفحص",
    "Checking…": "جارٍ الفحص…",
    "Account & community health": "صحة الحسابات والمجتمع",
    "Teams & safety health": "صحة الفرق والأمان",
    "Computing insights…": "جارٍ حساب المؤشرات…",
    "Growth & activity pulse": "نبض النمو والنشاط",
    "30d trend": "اتجاه 30 يوماً",
    "Registered & visiting audience by country.": "الجمهور المسجل والزوار حسب الدولة.",
    "Feature adoption & devices": "استخدام الميزات والأجهزة",
    "Live": "مباشر",
    "Platform & safety flow": "مخطط تدفق المنصة والأمان",
    "Live user journey from onboarding to focus & moderation.": "رحلة المستخدم الحية من التسجيل للتركيز والإشراف.",
    "Flowchart": "مخطط تدفق",
    "Peak load & traffic hours (24h UTC)": "ساعات الذروة والضغط (24 ساعة UTC)",
    "Analyzing…": "جارٍ التحليل…",
    "Platform activity": "نشاط المنصة",
    "Registrations": "التسجيلات",
    "Trust & safety queue is clear": "طابور الثقة والأمان فارغ",
    "No teams created yet": "لم يتم إنشاء فرق بعد",
    "No hourly traffic yet": "لا يوجد نشاط ساعي بعد",
    "Events": "الأحداث",
    "Loading reports…": "جارٍ تحميل البلاغات…",
    "Loading activity…": "جارٍ تحميل النشاط…",
    "Loading users…": "جارٍ تحميل المستخدمين…",
    "Loading teams…": "جارٍ تحميل الفرق…",
    "Loading warnings…": "جارٍ تحميل التحذيرات…",
    "Loading restrictions…": "جارٍ تحميل القيود…",
    "Loading appeals…": "جارٍ تحميل التظلمات…",
    "Loading…": "جارٍ التحميل…",
    "Newest first": "الأحدث أولاً",
    "Loading visits…": "جارٍ تحميل الزيارات…",
    "All reasons": "كل الأسباب",
    "Harassment": "مضايقة",
    "Spam": "رسائل مزعجة",
    "HateSpeech": "خطاب كراهية",
    "Hate Speech": "خطاب كراهية",
    "InappropriateContent": "محتوى غير لائق",
    "Inappropriate Content": "محتوى غير لائق",
    "Impersonation": "انتحال شخصية",
    "Cheating": "غش",
    "Bullying": "تنمر",
    "Malicious Links": "روابط ضارة",
    "Threats": "تهديدات",
    "Other": "أخرى",
    "Message": "رسالة",
    "Reference": "المرجع",
    "Issued": "تاريخ الإصدار",
    "State": "الحالة",
    "Live speed & health check": "فحص السرعة والصحة المباشر",
    "Ready": "جاهز",
    "API Probe": "فحص API",
    "DB": "قاعدة البيانات",
    "API P95": "زمن P95",
    "Median response": "الوسيط",
    "95th percentile": "النسبة المئوية 95",
    "99th percentile": "النسبة المئوية 99",
    "Responses ≥ 400": "الاستجابات ≥ 400",
    "No samples yet.": "لا توجد عينات بعد.",
    "Running diagnostics.": "جارٍ تشغيل الفحص.",
    "Obsidian (dark)": "أوبسيديان (داكن)",
    "FocusFlow (light)": "فوكس فلو (فاتح)",
    "Saturday": "السبت",
    "Sunday": "الأحد",
    "Monday": "الإثنين",
    "No countries resolved yet. Open a page in another browser/network and refresh after the background geolocation finishes.": "لم يتم تحديد دول بعد. افتح صفحة من متصفح أو شبكة أخرى ثم حدّث الصفحة.",
    "No device data yet.": "لا توجد بيانات أجهزة بعد.",
    "No browser data yet.": "لا توجد بيانات متصفحات بعد.",
    "No recent visits recorded yet.": "لم تُسجل زيارات حديثة بعد.",
    "Could not load this section.": "تعذّر تحميل هذا القسم.",
    "Degraded": "متدهور",
    "Unreachable": "غير متاح",
    "No administrative activity yet.": "لا يوجد نشاط إداري بعد.",
    "No users match these filters.": "لا يوجد مستخدمون يطابقون هذه الفلاتر.",
    "No teams match these filters.": "لا توجد فرق تطابق هذه الفلاتر.",
    "Related reports": "البلاغات ذات الصلة",

    // Teams workspace, settings preferences, admin console
    "Study workspace": "مساحة الدراسة",
    "A calmer place to study together. Pick a team, see who is around, and start a focus session.": "مساحة أهدأ للدراسة معاً. اختر فريقاً، واعرف من المتواجد، وابدأ جلسة تركيز.",
    "Create team": "إنشاء فريق",
    "Find a team": "ابحث عن فريق",
    "Your teams": "فرقك",
    "Your study space": "مساحة دراستك",
    "Create your first team": "أنشئ فريقك الأول",
    "Create your first study team or join one with an invite.": "أنشئ أول فريق دراسة لك أو انضم لفريق عبر دعوة.",
    "No match": "لا توجد نتائج",
    "Try another team name.": "جرّب اسم فريق آخر.",
    "A focus session is live": "جلسة تركيز نشطة الآن",
    "Join live session": "الانضمام للجلسة المباشرة",
    "Open team room": "فتح غرفة الفريق",
    "Copy invite": "نسخ الدعوة",
    "Invite link": "رابط الدعوة",
    "Invite": "دعوة",
    "Team details": "تفاصيل الفريق",
    "Your role": "دورك",
    "Last session": "آخر جلسة",
    "tasks completed": "مهام مكتملة",
    "Request sent": "تم إرسال الطلب",
    "Dismiss": "تجاهل",
    "member": "عضو",
    "members": "أعضاء",
    "Completed": "مكتمل",
    "Preferences": "التفضيلات",
    "Appearance": "المظهر",
    "Language": "اللغة",
    "Personal": "شخصي",
    "Choose the workspace light or dark look.": "اختر مظهر مساحة العمل الفاتح أو الداكن.",
    "Switch the whole workspace between English and Arabic.": "بدّل مساحة العمل بالكامل بين الإنجليزية والعربية.",
    "Appearance and language, saved on this device.": "المظهر واللغة، محفوظان على هذا الجهاز.",
    "English": "الإنجليزية",
    "Arabic": "العربية",
    "Console theme": "وضع لوحة التحكم",
    "Console language": "لغة لوحة التحكم",
    "Back to console": "العودة للوحة التحكم",
    "Start a new study room": "ابدأ غرفة دراسة جديدة",
    "Search or use an invite": "ابحث أو استخدم دعوة",
    "Opening team…": "جارٍ فتح الفريق…",
    "No members to show yet.": "لا يوجد أعضاء للعرض بعد.",
    "A session is live": "جلسة نشطة الآن",
    "Create a team or join one to see members, invite links, and live focus sessions.": "أنشئ فريقاً أو انضم لفريق لعرض الأعضاء ورابط الدعوة وجلسات التركيز المباشرة.",
    "Someone": "شخص ما",

    // Auth Pages (Login, Register, Forgot/Reset Password, Verify, OAuth)
    "Welcome back": "مرحباً بعودتك",
    "Log in to Focus Flow": "تسجيل الدخول إلى Focus Flow",
    "Continue your focus streak and pick up where you left off.": "واصل سلسلة تركيزك وأكمل من حيث توقفت.",
    "Password": "كلمة المرور",
    "Forgot password?": "نسيت كلمة المرور؟",
    "Show": "إظهار",
    "Hide": "إخفاء",
    "Show password": "إظهار كلمة المرور",
    "Hide password": "إخفاء كلمة المرور",
    "Log in": "تسجيل الدخول",
    "Resend verification email": "إعادة إرسال بريد التفعيل",
    "No account?": "ليس لديك حساب؟",
    "Sign up": "إنشاء حساب",
    "Get started": "ابدأ الآن",
    "Get Started": "ابدأ الآن",
    "Create your account": "أنشئ حسابك",
    "A calmer way to plan, focus and study together.": "طريقة أهدأ للتخطيط والتركيز والدراسة معاً.",
    "Full name": "الاسم الكامل",
    "8+ characters with a letter and a number.": "8 أحرف على الأقل تتضمن حرفاً ورقماً.",
    "Confirm password": "تأكيد كلمة المرور",
    "Already have an account?": "لديك حساب بالفعل؟",
    "Check your email": "تحقق من بريدك الإلكتروني",
    "Check your inbox": "تحقق من صندوق الوارد",
    "Back to login": "العودة لتسجيل الدخول",
    "Account recovery": "استعادة الحساب",
    "Forgot your password?": "هل نسيت كلمة المرور؟",
    "Enter your email and we will send you a reset link.": "أدخل بريدك الإلكتروني وسنرسل لك رابط إعادة التعيين.",
    "Send reset link": "إرسال رابط إعادة التعيين",
    "Password updated": "تم تحديث كلمة المرور",
    "You can now log in with your new password.": "يمكنك الآن تسجيل الدخول بكلمة المرور الجديدة.",
    "This reset link is incomplete": "رابط إعادة التعيين غير مكتمل",
    "Request a fresh link and try again.": "اطلب رابطاً جديداً وحاول مرة أخرى.",
    "Request a new link": "طلب رابط جديد",
    "Choose a new password": "اختر كلمة مرور جديدة",
    "Make it strong and different from your old one.": "اجعلها قوية ومختلفة عن السابقة.",
    "New password": "كلمة المرور الجديدة",
    "Confirm new password": "تأكيد كلمة المرور الجديدة",
    "Save new password": "حفظ كلمة المرور الجديدة",
    "Email verified": "تم توثيق البريد الإلكتروني",
    "Your account is ready. Log in and start your first focus session.": "حسابك جاهز. سجّل الدخول وابدأ أول جلسة تركيز.",
    "Continue to login": "المتابعة لتسجيل الدخول",
    "Confirm your email": "تأكيد بريدك الإلكتروني",
    "Click the button below to finish verifying this address. The link can only be used once.": "اضغط الزر بالأسفل لإتمام توثيق البريد. الرابط صالح للاستخدام مرة واحدة.",
    "Verify email": "توثيق البريد",
    "This link is invalid or expired": "هذا الرابط غير صالح أو منتهي الصلاحية",
    "Send a new link": "إرسال رابط جديد",
    "Finishing your sign-in…": "جارٍ إتمام تسجيل الدخول…",
    "This should only take a moment.": "سيستغرق هذا لحظات فقط.",
    "Sign-in failed": "فشل تسجيل الدخول",
    "We couldn't finish signing you in. Please try again.": "تعذّر إتمام تسجيل الدخول. يرجى المحاولة مرة أخرى.",
    "or continue with": "أو المتابعة باستخدام",
    "Study with intention": "ادرس بنيّة وتركيز",
    "Study together.": "ادرسوا معاً.",
    "Stay focused.": "حافظ على تركيزك.",
    "Plan your tasks, run Pomodoro sessions and keep each other going in live team rooms.": "خطّط لمهامك، وشغّل جلسات بومودورو، وشجعوا بعضكم في غرف الفرق المباشرة.",
    "Plan": "خطّط",
    "your day with priorities and due dates": "ليومك بالأولويات والمواعيد النهائية",
    "Focus": "ركّز",
    "with a timer that survives a refresh": "بمؤقت يستمر حتى مع تحديث الصفحة",
    "Grow": "تطوّر",
    "with a team leaderboard and shared sessions": "مع لوحة متصدري الفريق والجلسات المشتركة",
    "Focused study, calmer days.": "دراسة مركّزة، أيام أكثر هدوءاً.",

    // Main App Pages (Dashboard, Tasks, Focus, Teams, Library, Profile, Session)
    "Dashboard — Focus Flow": "لوحة التحكم — Focus Flow",
    "Hello there": "أهلاً بك",
    "Daily": "يومي",
    "Weekly": "أسبوعي",
    "This week": "هذا الأسبوع",
    "No finished tasks yet this week. A small start counts.": "لا توجد مهام منجزة هذا الأسبوع بعد. البداية الصغيرة تصنع فارقاً.",
    "Daily goal": "الهدف اليومي",
    "Weekly goal": "الهدف الأسبوعي",
    "Your completed tasks per team": "مهامك المكتملة لكل فريق",
    "You are not in any team yet.": "لست عضواً في أي فريق بعد.",
    "Today's tasks": "مهام اليوم",
    "Add items": "إضافة عناصر",
    "No teams yet": "لا توجد فرق بعد",
    "Create a team or join one to study together.": "أنشئ فريقاً أو انضم لفريق للدراسة معاً.",
    "Loading today's tasks…": "جارٍ تحميل مهام اليوم…",
    "Nothing due today": "لا توجد مهام مستحقة اليوم",
    "Enjoy the breathing room, or plan something small.": "استمتع بوقتك، أو خطّط لمهمة صغيرة.",
    "Mark": "تحديد",
    "Daily target": "الهدف اليومي",
    "Tasks you want to finish today.": "المهام التي تريد إنجازها اليوم.",
    "Weekly target": "الهدف الأسبوعي",
    "Tasks you want to finish this week.": "المهام التي تريد إنجازها هذا الأسبوع.",
    "Goals updated.": "تم تحديث الأهداف.",
    "Tasks — Focus Flow": "المهام — Focus Flow",
    "High": "عالية",
    "Medium": "متوسطة",
    "Low": "منخفضة",
    "Add a task above or enjoy the breathing room.": "أضف مهمة بالأعلى أو استمتع بوقتك.",
    "No upcoming tasks": "لا توجد مهام قادمة",
    "Future plans will show up here.": "ستظهر الخطط المستقبلية هنا.",
    "Nothing finished yet": "لم يكتمل شيء بعد",
    "Tick a task and it will land here.": "علّم على أي مهمة وستظهر هنا.",
    "No tasks yet": "لا توجد مهام بعد",
    "Add your first task above to get started.": "أضف أول مهمة بالأعلى للبدء.",
    "Loading tasks…": "جارٍ تحميل المهام…",
    "Task updated.": "تم تحديث المهمة.",
    "Task deleted.": "تم حذف المهمة.",
    "Focus minutes": "دقائق التركيز",
    "Break minutes": "دقائق الاستراحة",
    "Long break": "استراحة طويلة",
    "Pomodoro timer": "مؤقت بومودورو",
    "Focus and break cycles to keep your energy steady.": "دورات تركيز واستراحة للحفاظ على طاقتك.",
    "Normal clock": "ساعة عادية",
    "A simple count-up timer with no breaks.": "مؤقت تصاعدي بسيط بدون استراحات.",
    "Focus session — Focus Flow": "جلسة تركيز — Focus Flow",
    "Pause": "إيقاف مؤقت",
    "Resume": "استئناف",
    "Your box is empty": "صندوقك فارغ",
    "Add a task below to start ticking things off.": "أضف مهمة بالأسفل لتبدأ في إنجازها.",
    "Solo": "فردي",
    "Back to tasks": "العودة للمهام",
    "Refresh": "تحديث",
    "Library — Focus Flow": "المكتبة — Focus Flow",
    "Keep your notes, slides and references in one calm place.": "احفظ ملاحظاتك وشرائحك ومراجعك في مكان واحد هادئ.",
    "+ Add item": "+ إضافة عنصر",
    "Loading your library…": "جارٍ تحميل مكتبتك…",
    "Opening your library…": "جارٍ فتح مكتبتك…",
    "Your library is empty": "مكتبتك فارغة",
    "Upload notes, slides or references and they will be waiting here.": "ارفع ملاحظاتك أو ملفاتك وستجدها هنا.",
    "Profile — Focus Flow": "الملف الشخصي — Focus Flow",
    "Your account, your pace.": "حسابك، وبالسرعة التي تناسبك.",
    "Loading your profile…": "جارٍ تحميل ملفك الشخصي…",
    "Change picture": "تغيير الصورة",
    "PNG or JPG, up to 2 MB.": "PNG أو JPG بحد أقصى 2 ميجابايت.",
    "Account details": "تفاصيل الحساب",
    "Email changes are not available yet.": "تغيير البريد الإلكتروني غير متاح حالياً.",
    "Email notifications": "إشعارات البريد الإلكتروني",
    "Change password": "تغيير كلمة المرور",
    "Current password": "كلمة المرور الحالية",
    "At least 8 characters with a letter and a number.": "8 أحرف على الأقل تتضمن حرفاً ورقماً.",
    "Update password": "تحديث كلمة المرور",
    "Danger zone": "منطقة الخطر",
    "Deleting your account removes your tasks, library, teams and focus history. This cannot be undone.": "حذف حسابك يزيل مهامك ومكتبتك وفرقك وسجل تركيزك. لا يمكن التراجع عن ذلك.",
    "Teams — Focus Flow": "الفرق — Focus Flow",
    "Study alongside people who keep you going.": "ادرس مع أشخاص يشجعونك على الاستمرار.",
    "Loading your teams…": "جارٍ تحميل فرقك…",
    "Team room — Focus Flow": "غرفة الفريق — Focus Flow",
    "Opening the team room…": "جارٍ فتح غرفة الفريق…",
    "← All teams": "← كل الفرق",
    "Start Session": "بدء جلسة",
    "Chat": "المحادثة",
    "Shared tasks": "المهام المشتركة",
    "Members & leaderboard": "الأعضاء ولوحة المتصدرين",
    "Send": "إرسال",
    "Session room — Focus Flow": "غرفة الجلسة — Focus Flow",
    "Reconnecting… your timer keeps running on the server.": "جارٍ إعادة الاتصال… مؤقتك مستمر على الخادم.",
    "Joining the session…": "جارٍ الانضمام للجلسة…",
    "← Back to team": "← العودة للفريق",
    "Focus session": "جلسة تركيز",
    "Hide chat": "إخفاء المحادثة",
    "Show chat": "إظهار المحادثة",
    "Focus boxes": "صناديق التركيز",
    "Shared team box": "صندوق الفريق المشترك",
    "Everyone can add, tick and edit these tasks.": "يمكن للجميع إضافة وتحديد وتعديل هذه المهام.",
    "Session chat": "محادثة الجلسة",
    "Are you sure?": "هل أنت متأكد؟",
    "Confirm": "تأكيد",
    "Please wait…": "يرجى الانتظار…",
    "Please try again.": "يرجى المحاولة مرة أخرى.",
    "Gold": "ذهبي",
    "Silver": "فضي",
    "Bronze": "برونزي",
    "Saving…": "جارٍ الحفظ…",
    "Choose a new password.": "اختر كلمة مرور جديدة.",
    "Choose a password.": "اختر كلمة مرور.",
    "Enter a valid email address.": "أدخل بريدًا إلكترونيًا صالحًا.",
    "Enter your email address.": "أدخل بريدك الإلكتروني.",
    "Enter your full name.": "أدخل اسمك الكامل.",
    "Enter your password.": "أدخل كلمة المرور.",
    "Include at least one letter and one number.": "يتضمن حرفًا واحدًا ورقمًا واحدًا على الأقل.",
    "Name must be between 2 and 100 characters.": "يجب أن يكون الاسم بين 2 و100 حرف.",
    "Passwords do not match.": "كلمتا المرور غير متطابقتين.",
    "Repeat your new password.": "أعد إدخال كلمة المرور الجديدة.",
    "Repeat your password.": "أعد إدخال كلمة المرور.",
    "Use at least 8 characters.": "استخدم 8 أحرف على الأقل.",
    "Reported content is only available for message reports.": "المحتوى المُبلّغ عنه متاح فقط لبلاغات الرسائل.",
    "Only the reported message and a small surrounding context window were accessed. This inspection is audited.": "تم الوصول فقط إلى الرسالة المُبلّغ عنها وسياق صغير حولها. هذه المراجعة مسجلة.",
    "Measured from process CPU time.": "مقيس من وقت معالجة العملية.",
    "Process CPU counter unavailable.": "عداد معالجة العملية غير متاح.",
    "Drive info unavailable.": "معلومات القرص غير متاحة.",
    "Please log in again.": "يرجى تسجيل الدخول مرة أخرى.",
    "Something went wrong. Please try again.": "حدث خطأ ما. يرجى المحاولة مرة أخرى.",
    "Cannot reach the server. Check your connection and try again.": "تعذر الوصول إلى الخادم. تحقق من اتصالك وحاول مرة أخرى.",
    "Upload failed.": "فشل الرفع.",
    "Cannot reach the server.": "تعذر الوصول إلى الخادم.",
    "LOW RISK": "خطورة منخفضة",
    "MEDIUM RISK": "خطورة متوسطة",
    "HIGH RISK": "خطورة عالية",
    "Adding…": "جارٍ الإضافة…"
  };

  var DICT_LOWER = {};
  var REVERSE_LOWER = {};
  Object.keys(DICT).forEach(function (k) {
    DICT_LOWER[k.toLowerCase()] = DICT[k];
    REVERSE_LOWER[DICT[k].toLowerCase()] = k;
  });
  var observer = null;
  var translating = false;
  var timer = null;

  function readCookie(name) {
    var match = document.cookie.match(new RegExp("(?:^|; )" + name + "=([^;]*)"));
    return match ? decodeURIComponent(match[1]) : null;
  }

  function setLangCookie(lang) {
    document.cookie = "ff_lang=" + lang + "; path=/; max-age=31536000; SameSite=Lax";
  }

  function getLang() {
    var cookie = readCookie("ff_lang");
    if (cookie === "ar" || cookie === "en") return cookie;
    try { return localStorage.getItem("ff_lang") === "ar" ? "ar" : "en"; } catch (e) { return "en"; }
  }

  var PREFIX_PATTERNS = [
    [/^User · (.+)$/i, /^المستخدم · (.+)$/, "المستخدم · ", "User · "],
    [/^Team · (.+)$/i, /^الفريق · (.+)$/, "الفريق · ", "Team · "],
    [/^Report #(\d+)$/i, /^بلاغ #(\d+)$/, "بلاغ #", "Report #"],
    [/^Cancel warning #(\d+)$/i, /^إلغاء التحذير #(\d+)$/, "إلغاء التحذير #", "Cancel warning #"],
    [/^Add member to (.+)$/i, /^إضافة عضو إلى (.+)$/, "إضافة عضو إلى ", "Add member to "],
    [/^Remove member from (.+)$/i, /^إزالة عضو من (.+)$/, "إزالة عضو من ", "Remove member from "],
    [/^Appeal from (.+)$/i, /^تظلم من (.+)$/, "تظلم من ", "Appeal from "],
    [/^Community activation: (.+)$/i, /^تفعيل المجتمع: (.+)$/, "تفعيل المجتمع: ", "Community activation: "],
    [/^Host: (.+)$/i, /^المضيف: (.+)$/, "المضيف: ", "Host: "],
    [/^Last session winner: (.+)$/i, /^الفائز في الجلسة الأخيرة: (.+)$/, "الفائز في الجلسة الأخيرة: ", "Last session winner: "],
    [/^Hello, (.+)$/i, /^مرحباً، (.+)$/, "مرحباً، ", "Hello, "]
  ];

  var SENTENCE_PATTERNS = [
    [
      /^(\d+) tasks? overdue and (\d+) due today\. Start with the oldest one\.$/i,
      /^المهام المتأخرة: (\d+)، والمستحقة اليوم: (\d+)\. ابدأ بالأقدم\.$/,
      function (m) { return "المهام المتأخرة: $1، والمستحقة اليوم: $2. ابدأ بالأقدم.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "$1 tasks overdue and $2 due today. Start with the oldest one.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^(\d+) tasks? left today · (\d+) already done\.$/i,
      /^المتبقي اليوم: (\d+) · المنجز: (\d+)\.$/,
      function (m) { return "المتبقي اليوم: $1 · المنجز: $2.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "$1 tasks left today · $2 already done.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^(\d+) tasks? left today\.$/i,
      /^المتبقي اليوم: (\d+)\.$/,
      function (m) { return "المتبقي اليوم: $1.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "$1 tasks left today.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^Nothing due today\. (\d+) tasks? planned ahead\.$/i,
      /^لا شيء مستحق اليوم\. المهام القادمة: (\d+)\.$/,
      function (m) { return "لا شيء مستحق اليوم. المهام القادمة: $1.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "Nothing due today. $1 tasks planned ahead.".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^Daily goal · (\d+)%$/i,
      /^الهدف اليومي · (\d+)%$/,
      function (m) { return "الهدف اليومي · $1%".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "Daily goal · $1%".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^(\d+) tasks? due today$/i,
      /^المستحق اليوم: (\d+)$/,
      function (m) { return "المستحق اليوم: $1".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "$1 tasks due today".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^Best: (\d+) days?$/i,
      /^الأفضل: (\d+) يوم$/,
      function (m) { return "الأفضل: $1 يوم".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "Best: $1 days".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^([+-]?\d+) vs the 7 days before$/i,
      /^([+-]?\d+) مقارنة بالأيام السبعة السابقة$/,
      function (m) { return "$1 مقارنة بالأيام السبعة السابقة".replace(/\$(\d)/g, function (_, n) { return m[n]; }); },
      function (m) { return "$1 vs the 7 days before".replace(/\$(\d)/g, function (_, n) { return m[n]; }); }
    ],
    [
      /^(\d+)\s+active accounts with\s+(\d+)\s+new signups in the last 30 days\.?$/i,
      /^(\d+)\s+حسابات نشطة مع\s+(\d+)\s+تسجيلات جديدة في آخر 30 يوماً\.?$/,
      function (m) { return m[1] + " حسابات نشطة مع " + m[2] + " تسجيلات جديدة في آخر 30 يوماً."; },
      function (m) { return m[1] + " active accounts with " + m[2] + " new signups in the last 30 days."; }
    ],
    [
      /^(\d+)\s+active warnings,\s+(\d+)\s+escalated,\s+and\s+(\d+)\s+pending appeals\.?$/i,
      /^(\d+)\s+تحذيرات نشطة،\s+(\d+)\s+مصعّدة،\s+و(\d+)\s+طلبات تظلم معلقة\.?$/,
      function (m) { return m[1] + " تحذيرات نشطة، " + m[2] + " مصعّدة، و" + m[3] + " طلبات تظلم معلقة."; },
      function (m) { return m[1] + " active warnings, " + m[2] + " escalated, and " + m[3] + " pending appeals."; }
    ],
    [
      /^Based on (\d+) page visits? from (\d+) unique visitors? \(hashed IPs\)\. Countries come from IP geolocation; local\/private addresses are shown as Local network\.?$/i,
      /^استناداً إلى (\d+) زيارة صفحة من (\d+) زائر فريد \(عناوين IP مشفرة\)\. تُحدد الدول من الموقع الجغرافي؛ وتظهر العناوين المحلية كشبكة محلية\.?$/,
      function (m) { return "استناداً إلى " + m[1] + " زيارة صفحة من " + m[2] + " زائر فريد (عناوين IP مشفرة). تُحدد الدول من الموقع الجغرافي؛ وتظهر العناوين المحلية كشبكة محلية."; },
      function (m) { return "Based on " + m[1] + " page visits from " + m[2] + " unique visitors (hashed IPs). Countries come from IP geolocation; local/private addresses are shown as Local network."; }
    ],
    [
      /^(\d+)\s+countr(?:y|ies)$/i,
      /^(\d+)\s+دول(?:ة)?$/,
      function (m) { return m[1] + " دولة"; },
      function (m) { return m[1] + " countries"; }
    ],
    [
      /^(\d+)\s+visitors?$/i,
      /^(\d+)\s+زائر$/,
      function (m) { return m[1] + " زائر"; },
      function (m) { return m[1] + " visitors"; }
    ],
    [
      /^(\d+)\s+signed-in visitors?\s*·\s*(\d+)\s+new registrations?$/i,
      /^(\d+)\s+زوار مسجلين\s*·\s*(\d+)\s+تسجيلات جديدة$/,
      function (m) { return m[1] + " زوار مسجلين · " + m[2] + " تسجيلات جديدة"; },
      function (m) { return m[1] + " signed-in visitors · " + m[2] + " new registrations"; }
    ],
    [
      /^([\d.]+h)\s+logged across platform$/i,
      /^([\d.]+h)\s+مسجلة عبر المنصة$/,
      function (m) { return m[1] + " مسجلة عبر المنصة"; },
      function (m) { return m[1] + " logged across platform"; }
    ],
    [
      /^(\d+)\s+tasks \((\d+)\s+open,\s+(\d+)\s+done · (\d+)\s+done\/user\) and (\d+)\s+team messages\.?$/i,
      /^(\d+)\s+مهام \((\d+)\s+مفتوحة،\s+(\d+)\s+مكتملة · (\d+)\s+لكل مستخدم\) و(\d+)\s+رسائل فريق\.?$/,
      function (m) { return m[1] + " مهام (" + m[2] + " مفتوحة، " + m[3] + " مكتملة · " + m[4] + " لكل مستخدم) و" + m[5] + " رسائل فريق."; },
      function (m) { return m[1] + " tasks (" + m[2] + " open, " + m[3] + " done · " + m[4] + " done/user) and " + m[5] + " team messages."; }
    ],
    [
      /^(\d+)\s+of\s+(\d+)\s+\((\d+%)\)$/i,
      /^(\d+)\s+من\s+(\d+)\s+\((\d+%)\)$/,
      function (m) { return m[1] + " من " + m[2] + " (" + m[3] + ")"; },
      function (m) { return m[1] + " of " + m[2] + " (" + m[3] + ")"; }
    ],
    [
      /^(\d+)\s+of\s+(\d+)\s+tasks$/i,
      /^(\d+)\s+من\s+(\d+)\s+مهام$/,
      function (m) { return m[1] + " من " + m[2] + " مهام"; },
      function (m) { return m[1] + " of " + m[2] + " tasks"; }
    ],
    [
      /^(\d+)\s+of\s+(\d+)\s+done$/i,
      /^(\d+)\s+من\s+(\d+)\s+مكتملة$/,
      function (m) { return m[1] + " من " + m[2] + " مكتملة"; },
      function (m) { return m[1] + " of " + m[2] + " done"; }
    ],
    [
      /^(\d+)\s+items?\s+saved$/i,
      /^(\d+)\s+عناصر محفوظة$/,
      function (m) { return m[1] + " عناصر محفوظة"; },
      function (m) { return m[1] + " items saved"; }
    ],
    [
      /^Pomodoro · focus cycle (\d+) of (\d+)$/i,
      /^بومودورو · دورة التركيز (\d+) من (\d+)$/,
      function (m) { return "بومودورو · دورة التركيز " + m[1] + " من " + m[2]; },
      function (m) { return "Pomodoro · focus cycle " + m[1] + " of " + m[2]; }
    ],
    [
      /^(.+?) started a session in (.+?)\.?$/i,
      /^(.+?) بدأ جلسة في (.+?)\.?$/,
      function (m) { return m[1] + " بدأ جلسة في " + m[2] + "."; },
      function (m) { return m[1] + " started a session in " + m[2] + "."; }
    ],
    [
      /^(.+?) requested to join (.+?)\.?$/i,
      /^(.+?) طلب الانضمام إلى (.+?)\.?$/,
      function (m) { return m[1] + " طلب الانضمام إلى " + m[2] + "."; },
      function (m) { return m[1] + " requested to join " + m[2] + "."; }
    ],
    [
      /^Your request to join (.+?) was accepted\.?$/i,
      /^تم قبول طلبك للانضمام إلى (.+?)\.?$/,
      function (m) { return "تم قبول طلبك للانضمام إلى " + m[1] + "."; },
      function (m) { return "Your request to join " + m[1] + " was accepted."; }
    ],
    [
      /^Your request to join (.+?) was rejected\.?$/i,
      /^تم رفض طلبك للانضمام إلى (.+?)\.?$/,
      function (m) { return "تم رفض طلبك للانضمام إلى " + m[1] + "."; },
      function (m) { return "Your request to join " + m[1] + " was rejected."; }
    ],
    [
      /^New (user|team|message) report from (.+): (.+)\.?$/i,
      /^بلاغ (مستخدم|فريق|رسالة) جديد من (.+): (.+)\.?$/,
      function (m) { var t = m[1].toLowerCase() === "user" ? "مستخدم" : m[1].toLowerCase() === "team" ? "فريق" : "رسالة"; return "بلاغ " + t + " جديد من " + m[2] + ": " + m[3] + "."; },
      function (m) { return "New " + m[1].toLowerCase() + " report from " + m[2] + ": " + m[3] + "."; }
    ],
    [
      /^You received a strike\. Reason: (.+)$/i,
      /^تلقيت إنذارًا\. السبب: (.+)$/,
      function (m) { return "تلقيت إنذارًا. السبب: " + m[1]; },
      function (m) { return "You received a strike. Reason: " + m[1]; }
    ],
    [
      /^You received warning (\d+)\. Reason: (.+)$/i,
      /^تلقيت تحذيرًا رقم (\d+)\. السبب: (.+)$/,
      function (m) { return "تلقيت تحذيرًا رقم " + m[1] + ". السبب: " + m[2]; },
      function (m) { return "You received warning " + m[1] + ". Reason: " + m[2]; }
    ]
  ];

  function translateString(trimmed, lang, map) {
    if (!trimmed) return null;
    var key = trimmed.toLowerCase();
    if (Object.prototype.hasOwnProperty.call(map, key)) {
      return map[key];
    }
    for (var i = 0; i < PREFIX_PATTERNS.length; i++) {
      var p = PREFIX_PATTERNS[i];
      var re = lang === "ar" ? p[0] : p[1];
      var prefix = lang === "ar" ? p[2] : p[3];
      var m = trimmed.match(re);
      if (m) return prefix + m[1];
    }
    for (var j = 0; j < SENTENCE_PATTERNS.length; j++) {
      var sp = SENTENCE_PATTERNS[j];
      var sre = lang === "ar" ? sp[0] : sp[1];
      var fn = lang === "ar" ? sp[2] : sp[3];
      var sm = trimmed.match(sre);
      if (sm) return fn(sm);
    }
    return null;
  }

  function translateTextNodes(root, lang) {
    if (!root) return;
    var map = lang === "ar" ? DICT_LOWER : REVERSE_LOWER;
    translating = true;
    try {
      var walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
        acceptNode: function (n) {
          var p = n.parentElement;
          if (!p) return NodeFilter.FILTER_REJECT;
          var tag = p.tagName;
          if (tag === "SCRIPT" || tag === "STYLE" || tag === "CODE" || tag === "PRE" || tag === "SVG" || tag === "CANVAS") {
            return NodeFilter.FILTER_REJECT;
          }
          if (p.closest && p.closest("svg, .mermaid")) return NodeFilter.FILTER_REJECT;
          return NodeFilter.FILTER_ACCEPT;
        }
      });
      var node;
      while ((node = walker.nextNode())) {
        var raw = node.nodeValue;
        var trimmed = raw ? raw.trim() : "";
        var body = trimmed;
        var serverPrefix = "";
        if (body.indexOf(":(") === 0) {
          serverPrefix = ":(";
          body = body.slice(2).trim();
        }
        var translated = translateString(body, lang, map);
        if (translated) {
          node.nodeValue = raw.replace(trimmed, (serverPrefix ? serverPrefix + " " : "") + translated);
        }
      }
      if (root.querySelectorAll) {
        var inputs = root.querySelectorAll("input[placeholder], textarea[placeholder], [title], [aria-label]");
        inputs.forEach(function (inp) {
          ["placeholder", "title", "aria-label"].forEach(function (attr) {
            var val = (inp.getAttribute(attr) || "").trim();
            var translated = translateString(val, lang, map);
            if (translated) inp.setAttribute(attr, translated);
          });
        });
      }
    } finally {
      translating = false;
    }
  }

  var pendingNodes = new Set();
  function flushPending() {
    timer = null;
    if (translating || getLang() !== "ar" || pendingNodes.size === 0) {
      pendingNodes.clear();
      return;
    }
    var list = Array.from(pendingNodes);
    pendingNodes.clear();
    list.forEach(function (el) {
      if (document.body.contains(el)) translateTextNodes(el, "ar");
    });
  }

  function ensureObserver() {
    if (observer || !document.body || typeof MutationObserver === "undefined") return;
    observer = new MutationObserver(function (mutations) {
      if (translating || getLang() !== "ar") return;
      for (var i = 0; i < mutations.length; i++) {
        var added = mutations[i].addedNodes;
        for (var j = 0; j < added.length; j++) {
          var n = added[j];
          if (n.nodeType === 1) {
            pendingNodes.add(n);
          } else if (n.nodeType === 3 && n.parentElement) {
            pendingNodes.add(n.parentElement);
          }
        }
      }
      if (pendingNodes.size && !timer) {
        timer = setTimeout(flushPending, 24);
      }
    });
    observer.observe(document.body, { childList: true, subtree: true });
  }

  function applyLang(lang) {
    var safe = lang === "ar" ? "ar" : "en";
    try { localStorage.setItem("ff_lang", safe); } catch (e) {}
    setLangCookie(safe);
    document.documentElement.lang = safe;
    document.documentElement.dir = safe === "ar" ? "rtl" : "ltr";
    translateTextNodes(document.body, safe);
    try { window.dispatchEvent(new CustomEvent("ff:langchange", { detail: { lang: safe } })); } catch (e) {}
    ensureObserver();
    var toggles = document.querySelectorAll("[data-ff-lang-toggle]");
    toggles.forEach(function (btn) {
      var label = btn.querySelector("[data-lang-label]");
      if (label) label.textContent = safe === "ar" ? "EN" : "AR";
      btn.setAttribute("title", safe === "ar" ? "Switch to English" : "التبديل إلى العربية");
    });
  }

  function toggleLang() {
    var next = getLang() === "ar" ? "en" : "ar";
    applyLang(next);
    location.reload();
  }

  window.FocusFlowI18n = {
    getLang: getLang,
    applyLang: applyLang,
    toggleLang: toggleLang,
    t: function (text) {
      var lang = getLang();
      var map = lang === "ar" ? DICT_LOWER : REVERSE_LOWER;
      return translateString((text || "").trim(), lang, map) || text;
    },
    translate: function (root) { translateTextNodes(root || document.body, getLang()); }
  };

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", function () { applyLang(getLang()); });
  } else {
    applyLang(getLang());
  }
})();
