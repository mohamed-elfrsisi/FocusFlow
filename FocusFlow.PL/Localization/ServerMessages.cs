using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Localization;

namespace FocusFlow.PL.Localization;

public static class ServerMessages
{
    private static readonly Dictionary<string, string> Exact = new(StringComparer.OrdinalIgnoreCase)
    {
        ["A note can be at most 280 characters."] = "يمكن أن تكون الملاحظة 280 حرفًا على الأكثر.",
        ["Bio must be 190 characters or fewer."] = "يجب ألا تتجاوز النبذة 190 حرفًا.",
        ["Profile covers must be PNG or JPG."] = "يجب أن تكون صورة الغلاف PNG أو JPG.",
        ["Profile covers must be no more than 2 MB."] = "يجب ألا يتجاوز حجم صورة الغلاف 2 ميغابايت.",
        ["This profile is not available."] = "هذا الملف غير متاح.",
        ["This user has no cover picture."] = "لا يوجد صورة غلاف لهذا المستخدم.",
        ["You cannot add a note to your own profile."] = "لا يمكنك إضافة ملاحظة إلى ملفك الشخصي.",
        ["A suspended or banned account cannot be promoted."] = "لا يمكن ترقية حساب موقوف أو محظور.",
        ["A suspended or banned member cannot own a team."] = "لا يمكن لعضو موقوف أو محظور أن يمتلك فريقًا.",
        ["A suspended or banned user cannot be added to a team."] = "لا يمكن إضافة مستخدم موقوف أو محظور إلى فريق.",
        ["A suspended or banned user cannot own a team."] = "لا يمكن لمستخدم موقوف أو محظور أن يمتلك فريقًا.",
        ["A team needs at least one text channel."] = "يحتاج الفريق إلى قناة نصية واحدة على الأقل.",
        ["A team with this name already exists."] = "يوجد فريق بهذا الاسم بالفعل.",
        ["Access mode must be Open or Closed."] = "يجب أن يكون وضع الوصول مفتوحًا أو مغلقًا.",
        ["Action must be pause, resume or skipBreak."] = "يجب أن يكون الإجراء إيقافًا مؤقتًا أو استئنافًا أو تخطي استراحة.",
        ["Allowed file types are PDF, DOCX, PPTX, XLSX, TXT, PNG, JPG and JPEG."] = "أنواع الملفات المسموح بها هي PDF وDOCX وPPTX وXLSX وTXT وPNG وJPG وJPEG.",
        ["An account with this email already exists."] = "يوجد حساب بهذا البريد الإلكتروني بالفعل.",
        ["An appeal must reference a warning or a restriction."] = "يجب أن يشير التظلم إلى تحذير أو قيد.",
        ["Appeal not found."] = "التظلم غير موجود.",
        ["At least one active admin must remain."] = "يجب أن يبقى مسؤول نشط واحد على الأقل.",
        ["Attachment name is required and must be 255 characters or fewer."] = "اسم المرفق مطلوب ويجب ألا يتجاوز 255 حرفًا.",
        ["Attachment type must be image, audio or file."] = "يجب أن يكون نوع المرفق صورة أو صوتًا أو ملفًا.",
        ["Authentication is required."] = "المصادقة مطلوبة.",
        ["Category not found."] = "التصنيف غير موجود.",
        ["Channel names can only contain letters, numbers, spaces, dashes and underscores."] = "يمكن أن تحتوي أسماء القنوات على أحرف وأرقام ومسافات وشرطات وشرطات سفلية فقط.",
        ["Channel not found."] = "القناة غير موجودة.",
        ["Channel type must be Text or Voice."] = "يجب أن يكون نوع القناة نصية أو صوتية.",
        ["Choose a file to upload."] = "اختر ملفًا لرفعه.",
        ["Choose a picture to upload."] = "اختر صورة لرفعها.",
        ["Choose a valid emoji."] = "اختر رمزًا تعبيريًا صالحًا.",
        ["Completed tasks cannot be added to a session."] = "لا يمكن إضافة المهام المكتملة إلى جلسة.",
        ["Current password is incorrect."] = "كلمة المرور الحالية غير صحيحة.",
        ["Decision must be Approved or Rejected."] = "يجب أن يكون القرار مقبولًا أو مرفوضًا.",
        ["Default break minutes must be between 1 and 60."] = "يجب أن تكون دقائق الاستراحة الافتراضية بين 1 و60.",
        ["Default focus minutes must be between 5 and 180."] = "يجب أن تكون دقائق التركيز الافتراضية بين 5 و180.",
        ["Default long break minutes must be between 5 and 90."] = "يجب أن تكون دقائق الاستراحة الطويلة الافتراضية بين 5 و90.",
        ["Enter a nickname or user id."] = "أدخل لقبًا أو معرّف مستخدم.",
        ["Enter a valid email address."] = "أدخل بريدًا إلكترونيًا صالحًا.",
        ["Enter the session before adding tasks."] = "ادخل الجلسة قبل إضافة المهام.",
        ["Enter the session before editing your box."] = "ادخل الجلسة قبل تعديل صندوقك.",
        ["Files must be 20 MB or smaller."] = "يجب ألا يتجاوز حجم الملفات 20 ميغابايت.",
        ["Friend request not found."] = "طلب الصداقة غير موجود.",
        ["Friendship not found."] = "الصداقة غير موجودة.",
        ["Goal type must be Daily or Weekly."] = "يجب أن يكون نوع الهدف يوميًا أو أسبوعيًا.",
        ["Invalid attachment."] = "مرفق غير صالح.",
        ["Invalid email or password."] = "البريد الإلكتروني أو كلمة المرور غير صحيحة.",
        ["Invalid file path."] = "مسار الملف غير صالح.",
        ["Join request not found."] = "طلب الانضمام غير موجود.",
        ["Jwt:Key must be configured with at least 32 characters."] = "يجب تكوين Jwt:Key بما لا يقل عن 32 حرفًا.",
        ["Library item not found."] = "عنصر المكتبة غير موجود.",
        ["Max upload size must be between 1 and 100 MB."] = "يجب أن يكون الحد الأقصى لحجم الرفع بين 1 و100 ميغابايت.",
        ["Member not found in this team."] = "العضو غير موجود في هذا الفريق.",
        ["Member not found."] = "العضو غير موجود.",
        ["Message not found."] = "الرسالة غير موجودة.",
        ["Mute duration must be between 1 minute and 7 days."] = "يجب أن تكون مدة الكتم بين دقيقة واحدة و7 أيام.",
        ["Nicknames are 3-32 characters: letters, numbers, dots and underscores."] = "الألقاب من 3 إلى 32 حرفًا: حروف وأرقام ونقاط وشرطات سفلية.",
        ["No user found with that nickname or id."] = "لم يتم العثور على مستخدم بهذا اللقب أو المعرّف.",
        ["Notification not found."] = "الإشعار غير موجود.",
        ["Only an active admin may perform this action."] = "يمكن لمسؤول نشط فقط تنفيذ هذا الإجراء.",
        ["Only an email-verified account can be promoted."] = "يمكن ترقية حساب تم التحقق من بريده الإلكتروني فقط.",
        ["Only team members can do this."] = "يمكن لأعضاء الفريق فقط القيام بذلك.",
        ["Only team members can enter this session."] = "يمكن لأعضاء الفريق فقط دخول هذه الجلسة.",
        ["Only team members can open this team."] = "يمكن لأعضاء الفريق فقط فتح هذا الفريق.",
        ["Only team members can start a team session."] = "يمكن لأعضاء الفريق فقط بدء جلسة الفريق.",
        ["Only the author or the team owner can delete a message."] = "يمكن للمؤلف أو مالك الفريق فقط حذف رسالة.",
        ["Only the host can close this session."] = "يمكن للمضيف فقط إغلاق هذه الجلسة.",
        ["Only the host can control the timer."] = "يمكن للمضيف فقط التحكم في المؤقت.",
        ["Only the session starter can close it."] = "يمكن لمن بدأ الجلسة فقط إغلاقها.",
        ["Only the session starter can control the timer."] = "يمكن لمن بدأ الجلسة فقط التحكم في المؤقت.",
        ["Only the team owner can do this."] = "يمكن لمالك الفريق فقط القيام بذلك.",
        ["Only the thread starter or the team owner can archive a thread."] = "يمكن لمن بدأ المحادثة أو مالك الفريق فقط أرشفة محادثة.",
        ["Password is incorrect."] = "كلمة المرور غير صحيحة.",
        ["Password must be at least 8 characters and contain a letter and a number."] = "يجب أن تتكون كلمة المرور من 8 أحرف على الأقل وتحتوي على حرف ورقم.",
        ["Please verify your email before logging in."] = "يرجى التحقق من بريدك الإلكتروني قبل تسجيل الدخول.",
        ["Priority must be High, Medium or Low."] = "يجب أن تكون الأولوية عالية أو متوسطة أو منخفضة.",
        ["Profile picture not found."] = "صورة الملف الشخصي غير موجودة.",
        ["Profile pictures must be PNG or JPG."] = "يجب أن تكون صور الملف الشخصي بصيغة PNG أو JPG.",
        ["Profile pictures must be no more than 2 MB."] = "يجب ألا تتجاوز صور الملف الشخصي 2 ميغابايت.",
        ["Public registration is currently disabled by an administrator."] = "التسجيل العام معطّل حاليًا من قبل المسؤول.",
        ["Quadrant must be do, schedule, delegate or eliminate."] = "يجب أن يكون الربع do أو schedule أو delegate أو eliminate.",
        ["Report not found."] = "البلاغ غير موجود.",
        ["Reset token is required."] = "رمز إعادة التعيين مطلوب.",
        ["Restriction not found."] = "القيد غير موجود.",
        ["Role must be User or Admin."] = "يجب أن يكون الدور مستخدمًا أو مسؤولًا.",
        ["Selected owner user was not found."] = "لم يتم العثور على المستخدم المالك المحدد.",
        ["Session not found."] = "الجلسة غير موجودة.",
        ["Skip break is only available in Pomodoro sessions."] = "تخطي الاستراحة متاح فقط في جلسات بومودورو.",
        ["Something went wrong. Please try again."] = "حدث خطأ ما. يرجى المحاولة مرة أخرى.",
        ["Status must be all, open or done."] = "يجب أن تكون الحالة all أو open أو done.",
        ["Study mode must be Pomodoro or Normal."] = "يجب أن يكون وضع الدراسة بومودورو أو عاديًا.",
        ["Target must be between 1 and 1000 tasks."] = "يجب أن يكون الهدف بين 1 و1000 مهمة.",
        ["Target type must be Message or Team."] = "يجب أن يكون نوع الهدف رسالة أو فريقًا.",
        ["Task not found."] = "المهمة غير موجودة.",
        ["Team not found."] = "الفريق غير موجود.",
        ["Team task not found."] = "مهمة الفريق غير موجودة.",
        ["That nickname is already taken."] = "هذا اللقب مستخدم بالفعل.",
        ["The AI assistant is not available right now. Everything else still works."] = "مساعد الذكاء الاصطناعي غير متاح حاليًا. كل الميزات الأخرى تعمل.",
        ["The file content type does not match its extension."] = "نوع محتوى الملف لا يطابق امتداده.",
        ["The picture content type does not match its extension."] = "نوع محتوى الصورة لا يطابق امتدادها.",
        ["The reported message no longer exists."] = "الرسالة المُبلّغ عنها لم تعد موجودة.",
        ["The request is invalid."] = "الطلب غير صالح.",
        ["Access updated."] = "تم تحديث الوصول.",
        ["Account created. Check your email to verify your account."] = "تم إنشاء الحساب. تحقق من بريدك الإلكتروني لتوثيق حسابك.",
        ["Email verified."] = "تم توثيق البريد الإلكتروني.",
        ["If an account exists for that email, a password reset link has been sent."] = "إذا كان هناك حساب بهذا البريد، فقد تم إرسال رابط إعادة تعيين كلمة المرور.",
        ["If the account exists and is not verified, a new verification email has been sent."] = "إذا كان الحساب موجودًا وغير موثق، فقد تم إرسال رسالة تحقق جديدة.",
        ["Join request sent. The team owner will review it."] = "تم إرسال طلب الانضمام. سيراجعه مالك الفريق.",
        ["Password changed."] = "تم تغيير كلمة المرور.",
        ["Signed out."] = "تم تسجيل الخروج.",
        ["You left and the team was deleted because it had no other members."] = "لقد غادرت، وتم حذف الفريق لأنه لم يتبق به أعضاء آخرون.",
        ["You left the session."] = "لقد غادرت الجلسة.",
        ["You left the team."] = "لقد غادرت الفريق.",
        ["Your password has been reset. You can now log in."] = "تمت إعادة تعيين كلمة المرور. يمكنك تسجيل الدخول الآن.",
        ["Please verify your email before logging in. Check your inbox or resend the verification link."] = "يرجى التحقق من بريدك الإلكتروني قبل تسجيل الدخول. تحقق من صندوق الوارد أو أعد إرسال رابط التحقق.",
        ["Verification email sent."] = "تم إرسال رسالة التحقق.",
        ["Your session expired. Please log in again."] = "انتهت جلستك. يرجى تسجيل الدخول مرة أخرى.",
        ["Your account has been deleted. You can sign up again at any time."] = "تم حذف حسابك. يمكنك التسجيل مرة أخرى في أي وقت.",
        ["If that address is registered, a new verification link is on its way."] = "إذا كان هذا العنوان مسجلاً، فسيصل رابط تحقق جديد قريبًا.",
        ["If the account exists and is not verified, a new link is on its way."] = "إذا كان الحساب موجودًا وغير موثق، فسيصل رابط جديد قريبًا.",
        ["Verification links can only be used once and expire after 24 hours."] = "يمكن استخدام روابط التحقق مرة واحدة فقط وتنتهي صلاحيتها بعد 24 ساعة.",
        ["Please check the submitted values."] = "يرجى التحقق من القيم المُرسلة.",
        ["Invalid value."] = "قيمة غير صالحة.",
        ["The selected user is not a member of this team."] = "المستخدم المحدد ليس عضوًا في هذا الفريق.",
        ["The session is not on a break."] = "الجلسة ليست في وقت استراحة.",
        ["The sign-in request expired. Please try again."] = "انتهت صلاحية طلب تسجيل الدخول. يرجى المحاولة مرة أخرى.",
        ["The sign-in request is invalid. Please try again."] = "طلب تسجيل الدخول غير صالح. يرجى المحاولة مرة أخرى.",
        ["The sign-in request is missing its security state. Please try again."] = "طلب تسجيل الدخول يفتقد حالة الأمان. يرجى المحاولة مرة أخرى.",
        ["The sign-in request was cancelled or missing an authorization code."] = "تم إلغاء طلب تسجيل الدخول أو ينقصه رمز التفويض.",
        ["The stored file could not be found."] = "تعذر العثور على الملف المخزن.",
        ["This account is already an admin."] = "هذا الحساب مسؤول بالفعل.",
        ["This account is not an admin."] = "هذا الحساب ليس مسؤولًا.",
        ["This action is only available in a team session."] = "هذا الإجراء متاح فقط في جلسة فريق.",
        ["This appeal has already been decided."] = "تم البت في هذا التظلم بالفعل.",
        ["This file type is not allowed."] = "نوع الملف هذا غير مسموح.",
        ["This invite link is invalid."] = "رابط الدعوة هذا غير صالح.",
        ["This is not a voice channel."] = "هذه ليست قناة صوتية.",
        ["This is not your session."] = "هذه ليست جلستك.",
        ["This message has too many different reactions."] = "تحتوي هذه الرسالة على تفاعلات مختلفة كثيرة.",
        ["This message was deleted."] = "تم حذف هذه الرسالة.",
        ["This password reset link is invalid or has expired."] = "رابط إعادة تعيين كلمة المرور غير صالح أو منتهي الصلاحية.",
        ["This report has no message to delete."] = "لا يوجد في هذا البلاغ رسالة لحذفها.",
        ["This report is not linked to a team."] = "هذا البلاغ غير مرتبط بفريق.",
        ["This report is not linked to a user account."] = "هذا البلاغ غير مرتبط بحساب مستخدم.",
        ["This request has already been handled."] = "تمت معالجة هذا الطلب بالفعل.",
        ["This session has ended."] = "انتهت هذه الجلسة.",
        ["This session is already closed."] = "هذه الجلسة مغلقة بالفعل.",
        ["This task is already in your box."] = "هذه المهمة موجودة بالفعل في صندوقك.",
        ["This task is not in your box."] = "هذه المهمة ليست في صندوقك.",
        ["This task is part of a focus session. Remove it from the session first."] = "هذه المهمة جزء من جلسة تركيز. أزلها من الجلسة أولاً.",
        ["This team already has an active session."] = "هذا الفريق لديه جلسة نشطة بالفعل.",
        ["This team is locked by an administrator."] = "هذا الفريق مقفل من قبل المسؤول.",
        ["This thread is archived."] = "هذه المحادثة مؤرشفة.",
        ["This user has no profile picture."] = "هذا المستخدم ليس لديه صورة ملف شخصي.",
        ["This verification link is invalid or has expired."] = "رابط التحقق هذا غير صالح أو منتهي الصلاحية.",
        ["Thread not found."] = "المحادثة غير موجودة.",
        ["Threads cannot be started from inside another thread."] = "لا يمكن بدء محادثات من داخل محادثة أخرى.",
        ["Threads only exist in text channels."] = "توجد المحادثات فقط في القنوات النصية.",
        ["Timer mode must be Pomodoro or Normal."] = "يجب أن يكون وضع المؤقت بومودورو أو عاديًا.",
        ["Topic must be 250 characters or fewer."] = "يجب ألا يتجاوز الموضوع 250 حرفًا.",
        ["Transfer team ownership before removing the current owner."] = "انقل ملكية الفريق قبل إزالة المالك الحالي.",
        ["Unknown moderation action."] = "إجراء إشراف غير معروف.",
        ["Unknown notification type."] = "نوع إشعار غير معروف.",
        ["Unsupported sign-in provider."] = "مزود تسجيل دخول غير مدعوم.",
        ["User is already a member of this team."] = "المستخدم عضو في هذا الفريق بالفعل.",
        ["User not found."] = "المستخدم غير موجود.",
        ["Verification token is required."] = "رمز التحقق مطلوب.",
        ["Voice channels do not have text chat."] = "القنوات الصوتية لا تحتوي على دردشة نصية.",
        ["Warning ban threshold must be between 2 and 10."] = "يجب أن يكون حد الحظر بالتحذيرات بين 2 و10.",
        ["Warning not found."] = "التحذير غير موجود.",
        ["Week start day must be a valid day of week."] = "يجب أن يكون يوم بداية الأسبوع يومًا صالحًا من أيام الأسبوع.",
        ["You already have a pending request for this team."] = "لديك طلب معلق بالفعل لهذا الفريق.",
        ["You already have an active focus session."] = "لديك جلسة تركيز نشطة بالفعل.",
        ["You already have an open appeal for this decision."] = "لديك تظلم مفتوح بالفعل لهذا القرار.",
        ["You already sent this person a request."] = "لقد أرسلت لهذا الشخص طلبًا بالفعل.",
        ["You are already a member of this team."] = "أنت عضو في هذا الفريق بالفعل.",
        ["You are already friends."] = "أنتما صديقان بالفعل.",
        ["You are not a member of this team."] = "أنت لست عضوًا في هذا الفريق.",
        ["You are not in this session."] = "أنت لست في هذه الجلسة.",
        ["You are sending messages too fast. Slow down for a moment."] = "أنت ترسل الرسائل بسرعة كبيرة. تمهّل لحظة.",
        ["You can only appeal your own restrictions."] = "يمكنك الاستئناف على قيودك فقط.",
        ["You can only appeal your own warnings."] = "يمكنك الاستئناف على تحذيراتك فقط.",
        ["You can only edit your own messages."] = "يمكنك تعديل رسائلك فقط.",
        ["You can only message friends or people who share a team with you."] = "يمكنك مراسلة الأصدقاء أو الأشخاص الذين يشاركونك فريقًا فقط.",
        ["You can only report messages in teams you belong to."] = "يمكنك الإبلاغ عن الرسائل في الفرق التي تنتمي إليها فقط.",
        ["You can only report teams you belong to."] = "يمكنك الإبلاغ عن الفرق التي تنتمي إليها فقط.",
        ["You cannot accept this request."] = "لا يمكنك قبول هذا الطلب.",
        ["You cannot add yourself as a friend."] = "لا يمكنك إضافة نفسك كصديق.",
        ["You cannot decline this request."] = "لا يمكنك رفض هذا الطلب.",
        ["You cannot message yourself."] = "لا يمكنك مراسلة نفسك.",
        ["You cannot mute yourself."] = "لا يمكنك كتم نفسك.",
        ["You cannot perform this action on your own account."] = "لا يمكنك تنفيذ هذا الإجراء على حسابك الخاص.",
        ["You cannot report your own message."] = "لا يمكنك الإبلاغ عن رسالتك الخاصة.",
        ["You have too many pending friend requests."] = "لديك عدد كبير جدًا من طلبات الصداقة المعلقة.",
        ["You have used today's AI requests. Try again tomorrow."] = "لقد استخدمت طلبات الذكاء الاصطناعي المخصصة لليوم. حاول مرة أخرى غدًا.",
        ["You must be signed in to report."] = "يجب تسجيل الدخول للإبلاغ.",
        ["Accept the task before setting your own priority."] = "اقبل المهمة قبل أن تحدد أولويتك.",
        ["Action must be accept or reject."] = "يجب أن يكون الإجراء قبولًا أو رفضًا.",
        ["Choose the member this task is for."] = "اختر العضو الذي ستُسند إليه المهمة.",
        ["Choose the participant this task is for."] = "اختر المشارك الذي ستُسند إليه المهمة.",
        ["Enter the session before controlling the timer."] = "ادخل الجلسة قبل التحكم في المؤقت.",
        ["Only the member this task is assigned to can respond to it."] = "العضو المُسندة إليه المهمة فقط يمكنه الرد عليها.",
        ["Only the session host can assign tasks."] = "مضيف الجلسة فقط يمكنه إسناد المهام.",
        ["Only the session host or team owner can assign tasks."] = "مضيف الجلسة أو مالك الفريق فقط يمكنه إسناد المهام.",
        ["That member is not in this session."] = "هذا العضو ليس في هذه الجلسة.",
        ["This task is not assigned to anyone."] = "هذه المهمة غير مُسندة لأي شخص.",
        ["This task was not assigned to you."] = "هذه المهمة لم تُسند إليك.",
        ["Your account is suspended."] = "حسابك موقوف.",
    };

    private static readonly Dictionary<string, string> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["title"] = "العنوان",
        ["content"] = "المحتوى",
        ["message"] = "الرسالة",
        ["password"] = "كلمة المرور",
        ["newpassword"] = "كلمة المرور الجديدة",
        ["currentpassword"] = "كلمة المرور الحالية",
        ["email"] = "البريد الإلكتروني",
        ["name"] = "الاسم",
        ["fullname"] = "الاسم الكامل",
        ["nickname"] = "اللقب",
        ["reason"] = "السبب",
        ["subject"] = "الموضوع",
        ["topic"] = "الموضوع",
        ["priority"] = "الأولوية",
        ["quadrant"] = "الربع",
        ["status"] = "الحالة",
        ["role"] = "الدور",
        ["notiftype"] = "نوع الإشعار",
        ["file"] = "الملف",
        ["picture"] = "الصورة",
        ["avatar"] = "الصورة",
        ["teamname"] = "اسم الفريق",
        ["channelname"] = "اسم القناة",
        ["categoryname"] = "اسم التصنيف"
    };

    private static readonly (Regex Pattern, Func<Match, string> Build)[] Patterns =
    {
        (new Regex(@"^(?<field>.+?) must be between (?<min>\d+) and (?<max>\d+) characters\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب أن يكون {Field(m.Groups["field"].Value)} بين {m.Groups["min"].Value} و{m.Groups["max"].Value} حرفًا."),
        (new Regex(@"^Messages must be between 1 and (?<max>\d+) characters\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب أن تكون الرسائل بين حرف واحد و{m.Groups["max"].Value} حرفًا."),
        (new Regex(@"^(?<field>.+?) must be between 1 and (?<max>\d+) minutes\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب أن تكون {Field(m.Groups["field"].Value)} بين 1 و{m.Groups["max"].Value} دقيقة."),
        (new Regex(@"^Task (?<id>.+) was not found\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"لم يتم العثور على المهمة {m.Groups["id"].Value}."),
        (new Regex(@"^The file must be larger than 0 bytes and no more than (?<mb>\d+) MB\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب أن يكون حجم الملف أكبر من 0 بايت وألا يتجاوز {m.Groups["mb"].Value} ميغابايت."),
        (new Regex(@"^Profile pictures must be no more than (?<mb>\d+) MB\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب ألا تتجاوز صور الملف الشخصي {m.Groups["mb"].Value} ميغابايت."),
        (new Regex(@"^You are muted in this team for about (?<minutes>\d+) more minute\(s\)\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"تم كتمك في هذا الفريق لمدة {m.Groups["minutes"].Value} دقيقة تقريبًا."),
        (new Regex(@"^You were muted for (?<minutes>\d+) minutes because of repeated spam\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"تم كتمك لمدة {m.Groups["minutes"].Value} دقيقة بسبب التكرار المزعج."),
        (new Regex(@"^A team can have at most (?<n>\d+) categories\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يمكن أن يحتوي الفريق على {m.Groups["n"].Value} تصنيفات كحد أقصى."),
        (new Regex(@"^A team can have at most (?<n>\d+) channels\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يمكن أن يحتوي الفريق على {m.Groups["n"].Value} قنوات كحد أقصى."),
        (new Regex(@"^(?<name>.+) sign-in failed\. Please try again\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"فشل تسجيل الدخول عبر {m.Groups["name"].Value}. يرجى المحاولة مرة أخرى."),
        (new Regex(@"^(?<name>.+) did not return your profile\. Please try again\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"لم يُرجع {m.Groups["name"].Value} ملفك الشخصي. يرجى المحاولة مرة أخرى."),
        (new Regex(@"^(?<name>.+) did not return a usable account\. Please try again\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"لم يُرجع {m.Groups["name"].Value} حسابًا صالحًا. يرجى المحاولة مرة أخرى."),
        (new Regex(@"^(?<name>.+) sign-in is not enabled\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"تسجيل الدخول عبر {m.Groups["name"].Value} غير مفعّل."),
        (new Regex(@"^(?<name>.+) sign-in is not configured\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"تسجيل الدخول عبر {m.Groups["name"].Value} غير مُكوّن."),
        (new Regex(@"^Your email address is not verified with (?<name>.+)\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"بريدك الإلكتروني غير موثّق لدى {m.Groups["name"].Value}."),
        (new Regex(@"^The (?<field>.+?) field is required\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"حقل {Field(m.Groups["field"].Value)} مطلوب."),
        (new Regex(@"^The field (?<field>.+?) must be a string with a maximum length of (?<n>\d+)\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب ألا يتجاوز طول {Field(m.Groups["field"].Value)} {m.Groups["n"].Value} حرفًا."),
        (new Regex(@"^The field (?<field>.+?) must be between (?<min>-?\d+(?:\.\d+)?) and (?<max>-?\d+(?:\.\d+)?)\.$", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            m => $"يجب أن تكون قيمة {Field(m.Groups["field"].Value)} بين {m.Groups["min"].Value} و{m.Groups["max"].Value}.")
    };

    public static bool IsArabic =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);

    public static bool IsArabicFor(HttpContext context)
    {
        var cookie = context.Request.Cookies[FfCookieRequestCultureProvider.CookieName];
        if (string.Equals(cookie, "ar", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var feature = context.Features.Get<IRequestCultureFeature>();
        return feature is not null &&
               feature.RequestCulture.UICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);
    }

    public static string Localize(string? message) => Localize(message, IsArabic);

    public static string Localize(string? message, HttpContext context) => Localize(message, IsArabicFor(context));

    private static string Localize(string? message, bool isArabic)
    {
        if (string.IsNullOrWhiteSpace(message) || !isArabic)
        {
            return message ?? string.Empty;
        }

        var original = message;
        var prefix = string.Empty;
        var body = message;
        if (body.StartsWith(":(", StringComparison.Ordinal))
        {
            prefix = ":( ";
            body = body[2..].TrimStart();
        }

        var translated = TranslateBody(body);
        if (translated is null)
        {
            return original;
        }

        return prefix + translated;
    }

    private static string? TranslateBody(string body)
    {
        if (Exact.TryGetValue(body, out var exact))
        {
            return exact;
        }

        foreach (var (pattern, build) in Patterns)
        {
            var match = pattern.Match(body);
            if (match.Success)
            {
                return build(match);
            }
        }

        return null;
    }

    private static string Field(string raw)
    {
        var key = (raw ?? string.Empty).Trim();
        if (Fields.TryGetValue(key, out var label))
        {
            return label;
        }

        var normalized = key.Replace(" ", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty);
        return Fields.TryGetValue(normalized, out label) ? label : "الحقل";
    }
}
