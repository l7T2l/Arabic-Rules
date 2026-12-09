<div dir="rtl">

# ArabicRules

**قاعدة عامة لأساسيات الكتابة العربية، تصلح لأي برنامج أو لعبة**

[English version below](#english)

## ما هذا؟

هذا الكود قاعدة عامة لأساسيات الكتابة العربية. يستطيع أي مطوّر أن يعتمد عليها في أي برنامج أو لعبة. وهي تغطي:

- **وصل الحروف:** كل حرف يأخذ شكله الصحيح حسب مكانه في الكلمة، ومعه حرف «لا» ([له قسم خاص](#lam-alef-ar)).
- **ترتيب العربي مع الإنجليزي والأرقام** في السطر الواحد.
- **الأقواس:** تُرتَّب مع النص، وتُعكس صورتها داخل النص العربي.
- **المسطرة (مؤشر الكتابة):** أين تُرسم، وأين تذهب بالأسهم وبضغطة الماوس.
- **التظليل:** ما الذي يُلوَّن على الشاشة عند تحديد جزء من النص.
- **المسح:** ماذا يحذف Delete وماذا يحذف Backspace.

**اللغة:** الكود مكتوب بلغة C#‎. وإذا كان برنامجك بلغة أخرى فانقل القواعد من ملف الشرح [`docs/RULES.md`](docs/RULES.md) (بالإنجليزية): القواعد مشروحة فيه بالكلام، ومعها أمثلة من تشغيل فعلي. والكود نفسه مرجعك في التفاصيل الدقيقة، والنتائج المسجَّلة في `tests/vectors` ملفات نصية تقارن بها نقلك.

**لماذا؟** كثير من محركات الألعاب وأدوات الواجهات ترسم حروف النص واحداً بعد الآخر من اليسار إلى اليمين، ولا تصل الحروف ببعضها. فيظهر العربي فيها مقطَّعاً ومعكوساً، ومربع الكتابة فيها لا يعرف أين يضع المؤشر ولا ماذا يحذف.

هذا المستودع فيه القواعد التي تصلّح ذلك، مكتوبة بلغة C#‎ عادية: بلا محرك ألعاب، بلا نداء لنظام التشغيل، وبلا أي مكتبة خارجية. تنسخ ثلاثة ملفات إلى مشروعك وتستعملها.

القواعد لم تُكتب على الورق. خرجت من عمل طويل لإضافة العربية إلى برنامج حقيقي محرّكه لا يدعمها، وجُرّبت فيه عبر مئات البناءات. وسلوك مربع الكتابة قيس على متصفح كروم الحقيقي في ويندوز قبل أن يُقرَّر، والقياسات نفسها موجودة هنا، ومعها قائمة بالمواضع التي تخالف فيها القواعد كروم.

<a name="lam-alef-ar"></a>

## حرف «لا»

«لا» من أصعب المواضع في الكتابة العربية على برنامج لا يدعمها، وكان من أعند ما في هذا العمل. لهذا له قسم وحده.

### المشكلة

اللام والألف حرفان في النص، لكنهما يُكتبان برسم واحد: «لا». البرنامج الذي لا يدعم العربية يرسمهما حرفين منفصلين. ومن يضيف إليه العربية يجد في «لا» ثلاث عقبات:

1. **الشكل.** رسم كل حرف وحده يُظهرهما حرفين منفصلين: «ل ا». ووصل الحروف وحده يرسم لاماً موصولة بألف: «لـا». وكلاهما غير الرسم المعروف «لا».
2. **العدّ.** إذا دُمج الحرفان في رسم واحد صار النص المرسوم أقصر بحرف من النص المكتوب: «سلام» أربعة حروف، ورسمها ثلاثة. فإن لم يُحسب لهذا حساب انزاح كل موضع بعد «لا» حرفاً: المسطرة تُرسم في غير مكانها، وضغطة الماوس تقع على حرف آخر، والتظليل يغطي غير المحدَّد، والمسح يأخذ حرفاً غير المقصود. وكل «لا» أخرى في السطر تزيد الانزياح حرفاً.
3. **الحركات.** في النص المشكول تقع حركة بين اللام والألف، مثل «لِإِخْوَانِهِ». والكود الذي ينظر إلى الحرف الذي بعد اللام مباشرة يجد حركة لا ألفاً، فلا يدمج.

### كيف حُلَّت هنا

**1. الأشكال الأربعة.** اللام تندمج مع كل واحدة من الألفات الأربع. ولكل واحدة رسمان: رسم حين لا تتصل اللام بما قبلها، ورسم حين تتصل به.

| | اللام لا تتصل بما قبلها | اللام تتصل بما قبلها |
|---|---|---|
| لا | `U+FEFB` | `U+FEFC` |
| لأ | `U+FEF7` | `U+FEF8` |
| لإ | `U+FEF9` | `U+FEFA` |
| لآ | `U+FEF5` | `U+FEF6` |

**2. الحركات بين اللام والألف.** الحركة لا تمنع الدمج. يندمج الحرفان في رسم واحد، وتبقى الحركات كلها بعده بترتيبها. «لِإِخْوَانِهِ» تبدأ بلام، ثم كسرة، ثم ألف تحتها همزة، ثم كسرة. وتخرج: `U+FEF9`، ثم الكسرتان `U+0650 U+0650`، ثم بقية الكلمة.

**3. العدّ لا ينزاح.** لمربع الكتابة دالة تشكيل تحفظ الطول، هي `ArabicText.ShapeKeepLength`: تضع مكان الألف حرفاً بلا عرض (`U+200B`). فيبقى لكل حرف مكتوب خانته، ويبقى كل موضع في النص المرسوم هو نفسه في النص المكتوب، مهما كثرت «لا» في السطر.

**4. المسطرة.** عند بناء جدول مواضع السطر تُقسم خانة «لا» نصفين: الأيمن للام، والأيسر للألف (الدالة `Core.LabPenTable` تبيّن الطريقة). فالمسطرة تقف قبل «لا»، وفي وسطها، وبعدها. والسهم يعبرها بضغطتين، حرفاً حرفاً. وضغطة الماوس قرب وسطها تضع المسطرة بين اللام والألف.

**5. التظليل.** تحديد اللام وحدها يظلل النصف الأيمن من «لا»، وتحديد الألف وحدها يظلل النصف الأيسر.

**6. المسح.** Delete قبل اللام يحذف اللام وحدها، ومعها حركاتها إن وُجدت، فتبقى الألف وتأخذ شكلها العادي. وDelete قبل الألف يحذف الألف ومعها حركاتها، فترجع اللام لاماً عادية. وBackspace يحذف حرفاً واحداً أو حركة واحدة في كل ضغطة.

في الكلمة المشكولة تبقى حركة اللام وحركة الألف على رسم واحد. ومكان رسم كل واحدة منهما يحدده خطك والرسّام عندك.

### أمثلة من الاختبارات

في `tests/corpus.txt` قسم اسمه `lam-alef` فيه 18 نصاً، ولها أكثر من 2,000 سطر مسجَّل في `tests/vectors`. وهذه أمثلة منه ومن قسم `marks`، بأرقام يونيكود وبترتيب الكتابة:

| النص | كما كُتب | بعد التشكيل | بالطول المحفوظ |
|---|---|---|---|
| لا | <code dir="ltr">0644 0627</code> | `FEFB` | `FEFB 200B` |
| بلا | <code dir="ltr">0628 0644 0627</code> | `FE91 FEFC` | `FE91 FEFC 200B` |
| لأ | <code dir="ltr">0644 0623</code> | `FEF7` | `FEF7 200B` |
| لإ | <code dir="ltr">0644 0625</code> | `FEF9` | `FEF9 200B` |
| لآ | <code dir="ltr">0644 0622</code> | `FEF5` | `FEF5 200B` |
| للأبد | <code dir="ltr">0644 0644 0623 0628 062F</code> | `FEDF FEF8 FE91 FEAA` | `FEDF FEF8 200B FE91 FEAA` |
| لَا | <code dir="ltr">0644 064E 0627</code> | `FEFB 064E` | `FEFB 064E 200B` |
| لِأَنَّ | <code dir="ltr">0644 0650 0623 064E 0646 064E 0651</code> | `FEF7 0650 064E FEE5 064E 0651` | `FEF7 0650 200B 064E FEE5 064E 0651` |
| لِإِنْجَازِهِ | <code dir="ltr">0644 0650 0625 0650 0646 0652 062C 064E 0627 0632 0650 0647 0650</code> | `FEF9 0650 0650 FEE7 0652 FEA0 064E FE8E FEAF 0650 FEE9 0650` | `FEF9 0650 200B 0650 FEE7 0652 FEA0 064E FE8E FEAF 0650 FEE9 0650` |

**المسطرة والتظليل والمسح حول «لا».** خذ كلمة «سلام»، وعرض كل رسم فيها 10. على الشاشة من اليسار: الميم من 0 إلى 10، ثم «لا» من 10 إلى 20 (نصف الألف من 10 إلى 15، ونصف اللام من 15 إلى 20)، ثم السين من 20 إلى 30. والمواضع بترتيب الكتابة: 0 قبل السين، 1 قبل اللام، 2 بين اللام والألف، 3 قبل الميم، 4 آخر الكلمة.

| السؤال | النتيجة المسجَّلة |
|---|---|
| أين تُرسم المسطرة للمواضع 0 و1 و2 و3 و4؟ | عند 30 و20 و15 و10 و0. الموضع 2 في وسط «لا». |
| السهم الأيسر من الموضع 0 | يذهب إلى 1، ثم 2، ثم 3، ثم 4. |
| ضغطة الماوس عند 17.5 | الموضع 1 (قبل اللام). |
| ضغطة الماوس عند 13.75 أو 16.25 | الموضع 2 (بين اللام والألف). |
| ضغطة الماوس عند 11.25 | الموضع 3 (بعد الألف). |
| تظليل المواضع من 0 إلى 2 (السين واللام) | يُلوَّن من 15 إلى 30. |
| تظليل المواضع من 2 إلى 4 (الألف والميم) | يُلوَّن من 0 إلى 15. |
| Delete عند الموضع 1 | يحذف اللام وحدها. |
| Delete عند الموضع 2 | يحذف الألف وحدها. |

وفي «لِإِنْجَازِهِ» (مسجَّل أيضاً): أول مواضع المسطرة 0 و2 و4، أي قبل اللام، ثم بين اللام بكسرتها والألف بكسرتها، ثم بعدهما. وDelete عند الموضع 0 يحذف اللام مع كسرتها، وعند الموضع 2 يحذف الألف مع كسرتها.

الشرح الكامل في `docs/RULES.md` (بالإنجليزية): قسم [Lam-alef](docs/RULES.md#lam-alef) للأشكال، وقسم [A worked line](docs/RULES.md#a-worked-line) وما بعده للمسطرة وضغطة الماوس والأسهم والتظليل على سطر فيه «لا»، وقسم [Delete and Backspace](docs/RULES.md#delete-and-backspace) للمسح.

## الغرض منه للمطورين

- **تستعمله كما هو:** تعطيه النص كما كُتب، فيعطيك النص جاهزاً للرسم من اليسار إلى اليمين.
- **تبني عليه مربع كتابة:** فيه حساب مكان المؤشر، والضغط بالماوس، والأسهم، والتحديد، وHome وEnd، وما يحذفه Delete وBackspace.
- **تتعلم منه:** شرح كل قاعدة موجود، ومعه جداول تبيّن ماذا يفعل كروم في كل حالة، فتعرف ماذا ينتظر المستخدم.
- **تعدّله وأنت مطمئن:** معه 48,308 سطر اختبار مسجَّل. أي تغيير في قاعدة يظهر فوراً.

## ماذا تفعل القواعد؟

| القاعدة | ما تفعله |
|---|---|
| تشكيل الحروف | تختار لكل حرف شكله (منفصل، أول، وسط، آخر) وتدمج اللام مع الألف. تشمل الحروف الموجودة في جداول «أشكال العرض» في يونيكود: حروف العربية والحروف الزائدة في الفارسية والأردية وغيرهما. الحرف الذي ليس له شكل عرض يبقى كما هو. |
| اتجاه الفقرة | يمين إذا كان أول حرف عربياً. وإذا لم يكن، يبقى يميناً إن كانت الحروف العربية أكثر من غيرها. |
| ترتيب السطر | ترتّب العربي والإنجليزي والأرقام والأقواس في السطر الواحد ليُرسم من اليسار إلى اليمين. |
| عكس الأقواس | داخل النص العربي يصير `(` هو `)` وهكذا لكل الرموز التي لها صورة معكوسة. |
| مربع الكتابة | أين يُرسم المؤشر، أي موضع يقابل ضغطة الماوس، أين يذهب السهم يميناً ويساراً، مستطيلات التحديد، الانتقال بين الأسطر، Home وEnd في السطر الملفوف. |
| وحدات النص | الحرف مع حركاته وحدة واحدة للأسهم. Delete يحذف الحرف مع حركاته، وBackspace يحذف حركة حركة. الكلمة، وما يحدده الدبل كليك، والسحب كلمة كلمة. |
| سجل التراجع | سجل بسيط للتراجع والإعادة يحفظ النص وطرفَي التحديد. |
| النص المشكَّل مسبقاً | تخبرك أن النص شكّلته أداة أخرى من قبل، لتعرضه أنت كما هو بلا ترتيب جديد (وفيها محاولة تجريبية لإرجاعه إلى أصله). |

## محتويات المستودع

| المكان | ما فيه |
|---|---|
| `src/ArabicRules/Core.cs` | القواعد كلها. منقولة كما هي من الكود الذي جُرّبت فيه، بلا تعليقات. |
| `src/ArabicRules/ArabicText.cs` | المدخل الموثَّق لعرض النص. |
| `src/ArabicRules/TextUnits.cs` | المدخل الموثَّق لوحدات التحرير. |
| `src/Optional/WindowsIcuBreaks.cs` | اختياري ولويندوز فقط: يأخذ حدود الحروف والكلمات من مكتبة ICU الموجودة في ويندوز. |
| `examples/Example.cs` | أصغر مثال للاستعمال. |
| `tests/` | أداة الاختبار، 410 نصوص، والنتائج المسجَّلة، وملف `run_tests.bat`. |
| `docs/RULES.md` | شرح كل قاعدة بأمثلة (بالإنجليزية). |
| `docs/API.md` | مرجع كل دالة عامة (بالإنجليزية). |
| `docs/chrome-measurements/` | 22 جدول قياس على كروم الحقيقي، وشرحها، وأين توافقها القواعد وأين تخالفها. |

## ما ليس فيه، ولماذا

- **لا خطوط.** الخط تختاره أنت. يلزم أن يحتوي على «أشكال العرض العربية» (U+FB50 إلى U+FDFF، وU+FE70 إلى U+FEFF).
- **لا ملفات لعبة ولا ملفات محرك.**
- **لا أداة تركيب، ولا أي كود يربط القواعد ببرنامج معيّن** أو يعدّل ملفاته أو يدخل ذاكرته. هنا القواعد وحدها.
- **لا سجلات تشغيل ولا صور ولا تقارير قديمة.**
- **قواعد لم تُفصل بعد:** في العمل الأصلي مجموعة ثانية من القواعد مكتوبة على أنواع مكوّن نصوص بعينه. فصلها عنه لم يتم، فليست هنا.

## الاستعمال باختصار

</div>

```csharp
using ArabicRules;

string logical = "سلام (abc) 123";                  // النص كما كُتب
bool rtl       = ArabicText.IsRightToLeft(logical);  // true
string visual  = ArabicText.ToVisual(logical);       // ارسمه من اليسار إلى اليمين، وحاذِه يميناً إذا كان rtl
```

<div dir="rtl">

الأمثلة الكاملة والنتائج بالأرقام في [القسم الإنجليزي](#quick-start) وفي `examples/Example.cs`.

## الاختبارات

في ويندوز شغّل `tests\run_tests.bat`. لا يثبّت شيئاً. يستعمل المترجم الموجود في ويندوز أصلاً، ويطبع في آخره `ALL TESTS PASSED`. ومع ‎.NET SDK: من مجلد `tests` شغّل `dotnet run -c Release -- verify vectors`.

- **48,308** سطراً مسجَّلاً، كلها مطابقة، على ‎.NET Framework 4 وعلى ‎.NET 10.
- **29,067** فحصاً إضافياً للمدخلَين الموثَّقَين.
- **ماذا تثبت هذه الاختبارات؟** النتائج سُجّلت من الكود الأصلي الذي جُرّبت فيه القواعد، ثم أُعيدت على هذه النسخة المفصولة. فهي تثبت أن الفصل لم يغيّر شيئاً، وتحميك عند أي تعديل. وهي لا تثبت مطابقة معيار يونيكود.

## الحدود المعروفة

هذه قواعد عملية وليست تطبيقاً كاملاً لمعيار يونيكود. أهم حدودها:

- أوامر الاتجاه المخفية من نوع التضمين والإجبار والعزل (مثل RLE وRLO وLRI) لا تُطبَّق. أما العلامات LRM وRLM وALM فتعمل في ترتيب السطر، ولا تدخل في حساب اتجاه الفقرة.
- مستويات الاتجاه ثلاثة فقط (0 و1 و2)، وهي تكفي للعربي مع الإنجليزي والأرقام.
- الاتجاه يُحسب مرة واحدة للنص كله الذي تعطيه للدالة.
- قوس بلا زوج بين كلمتين عربيتين (مثل الوجوه `:(`) يُرتَّب بطريقة تختلف عن كروم.
- الدبل كليك يقطع الكلمة عند الفاصلة العليا (`don't`) وعند فاصلة الأرقام (`3.14`).
- الحركة تأتي قبل حرفها في نص الرسم، ومكان رسمها يعتمد على الخط وعلى الرسّام عندك.
- الحروف لا تتصل ببعضها عبر وسم تنسيق (مثل `<b>`) في وسط الكلمة.
- الدوال تستعمل مخازن مشتركة، فنادِها من خيط واحد.

التفاصيل والأمثلة في `docs/RULES.md`، والمقارنة مع كروم سطراً سطراً في `docs/chrome-measurements/README.md`.

## الرخصة والتوقيع

الرخصة: Apache License 2.0 (ملف `LICENSE`، ومعه ملف `NOTICE`).

**Reem (7T2)**

</div>

---

<a name="english"></a>

# ArabicRules (English)

**A general base for the basics of Arabic writing, for any application or game**

## What is this?

This code is a general base for the basics of Arabic writing. Any developer can build on it in any application
or game. It covers:

- **Joining the letters.** Every letter gets the right shape for its place in the word, including lam-alef «لا»
  (it has [its own section](#lam-alef-en)).
- **Ordering Arabic with English words and numbers** on one line.
- **Brackets.** They are ordered with the text, and their picture is mirrored inside Arabic text.
- **The caret.** Where it is drawn, and where it goes on an arrow key and on a mouse press.
- **Selection.** What is painted on the screen when part of the text is selected.
- **Deleting.** What Delete removes and what Backspace removes.

**Language.** The code is written in C#. If your program is written in another language, port the rules from
the explanation in [`docs/RULES.md`](docs/RULES.md): the rules are described there in words, with examples taken
from real runs. The source code is your reference for the fine details, and the recorded results in
`tests/vectors` are plain text files that you can compare your port against.

**Why.** Many game engines and UI toolkits draw the characters of a string one after another from left to
right and do not join letters. Arabic comes out broken into separate letters and reversed, and their text boxes
do not know where to put the caret or what to delete.

This repository holds the rules that fix that, as plain C#: no engine, no operating-system call, no
third-party library. You copy three files into your project and call them.

The rules were not written on paper. They came out of a long piece of work that added Arabic to a real
application whose engine has none, and they were tried there through hundreds of builds. The behaviour of the
text box was measured on real Chrome on Windows before it was decided. Those measurements are in this
repository too, together with the list of points where the rules differ from Chrome.

<a name="lam-alef-en"></a>

## Lam-alef («لا»)

Lam-alef is one of the hardest spots of Arabic writing for a program that has no Arabic support, and it was one
of the most stubborn parts of this work. That is why it has a section of its own.

### The problem

Lam and alef are two letters in the text, but they are written as one shape: «لا». A program without Arabic
support draws them as two separate letters. Whoever adds Arabic to it meets three obstacles at «لا»:

1. **The shape.** Drawing every letter on its own shows two separate letters: «ل ا». Joining the letters and
   nothing more draws a lam joined to an alef: «لـا». Neither is the shape that readers know, «لا».
2. **The count.** Once the two letters become one drawn shape, the drawn text is one character shorter than the
   typed text: «سلام» is four letters and three shapes. When nothing accounts for that, every position after the
   «لا» is off by one: the caret is drawn in the wrong place, a mouse press lands on another letter, the selection
   covers the wrong range, and deleting removes the wrong letter. Every further «لا» on the line adds one more.
3. **The marks.** In vowelled text a mark sits between the lam and the alef, as in «لِإِخْوَانِهِ». Code that
   looks only at the character right after the lam finds a mark, not an alef, and does not join the two.

### How it is solved here

**1. The four forms.** Lam joins with each of the four alefs. Each pair has two shapes: one when the lam does
not join to the letter before it, and one when it does.

| | Lam does not join to the letter before | Lam joins to the letter before |
|---|---|---|
| «لا» lam, alef | `U+FEFB` | `U+FEFC` |
| «لأ» lam, alef with hamza above | `U+FEF7` | `U+FEF8` |
| «لإ» lam, alef with hamza below | `U+FEF9` | `U+FEFA` |
| «لآ» lam, alef with madda | `U+FEF5` | `U+FEF6` |

**2. Marks between lam and alef.** A mark does not stop the ligature. The two letters become one shape, and all
the marks are kept after it, in their order. «لِإِخْوَانِهِ» starts with lam, kasra, alef with hamza below, kasra.
It comes out as `U+FEF9`, then the two kasras `U+0650 U+0650`, then the rest of the word.

**3. The count does not shift.** For a text box there is a shaping function that keeps the length,
`ArabicText.ShapeKeepLength`: it puts a zero-width character (`U+200B`) where the alef was. Every typed character
keeps its own slot, so a position in the drawn text is the same position in the typed text, however many «لا»
the line has.

**4. The caret.** When the table of positions of a line is built, the cell of «لا» is split in two halves: the
right half for the lam and the left half for the alef (`Core.LabPenTable` shows how). The caret can stand before
«لا», in its middle, and after it. An arrow key crosses it in two presses, letter by letter. A mouse press near
its middle puts the caret between the lam and the alef.

**5. Selection.** Selecting the lam alone paints the right half of «لا». Selecting the alef alone paints the
left half.

**6. Deleting.** Delete before the lam removes the lam alone, with its marks when it has any; the alef stays and
takes its ordinary shape. Delete before the alef removes the alef with its marks, and the lam becomes an ordinary
lam again. Backspace removes one letter or one mark at each press.

In a vowelled word the mark of the lam and the mark of the alef stay on one drawn shape. Where each of them is
drawn is decided by your font and your renderer.

### Examples from the tests

`tests/corpus.txt` has a section named `lam-alef` with 18 strings, and `tests/vectors` holds more than 2,000
recorded lines for them. Here are examples from it and from the section `marks`, as Unicode code points in typing order:

| Text | As typed | Shaped | Shaped, length kept |
|---|---|---|---|
| «لا» | `0644 0627` | `FEFB` | `FEFB 200B` |
| «بلا» | `0628 0644 0627` | `FE91 FEFC` | `FE91 FEFC 200B` |
| «لأ» | `0644 0623` | `FEF7` | `FEF7 200B` |
| «لإ» | `0644 0625` | `FEF9` | `FEF9 200B` |
| «لآ» | `0644 0622` | `FEF5` | `FEF5 200B` |
| «للأبد» | `0644 0644 0623 0628 062F` | `FEDF FEF8 FE91 FEAA` | `FEDF FEF8 200B FE91 FEAA` |
| «لَا» | `0644 064E 0627` | `FEFB 064E` | `FEFB 064E 200B` |
| «لِأَنَّ» | `0644 0650 0623 064E 0646 064E 0651` | `FEF7 0650 064E FEE5 064E 0651` | `FEF7 0650 200B 064E FEE5 064E 0651` |
| «لِإِنْجَازِهِ» | `0644 0650 0625 0650 0646 0652 062C 064E 0627 0632 0650 0647 0650` | `FEF9 0650 0650 FEE7 0652 FEA0 064E FE8E FEAF 0650 FEE9 0650` | `FEF9 0650 200B 0650 FEE7 0652 FEA0 064E FE8E FEAF 0650 FEE9 0650` |

**Caret, selection and deleting around «لا».** Take the word «سلام» (seen, lam, alef, meem), with every drawn
shape 10 wide. On the screen from the left: meem from 0 to 10, then «لا» from 10 to 20 (the half of the alef from 10 to
15, the half of the lam from 15 to 20), then seen from 20 to 30. The positions in typing order: 0 before seen,
1 before lam, 2 between lam and alef, 3 before meem, 4 at the end of the word.

| Question | Recorded result |
|---|---|
| Where is the caret drawn for positions 0, 1, 2, 3 and 4? | At 30, 20, 15, 10 and 0. Position 2 is in the middle of «لا». |
| The Left key from position 0 | Goes to 1, then 2, then 3, then 4. |
| A mouse press at 17.5 | Position 1 (before the lam). |
| A mouse press at 13.75 or 16.25 | Position 2 (between the lam and the alef). |
| A mouse press at 11.25 | Position 3 (after the alef). |
| Selecting positions 0 to 2 (seen and lam) | Paints from 15 to 30. |
| Selecting positions 2 to 4 (alef and meem) | Paints from 0 to 15. |
| Delete at position 1 | Removes the lam alone. |
| Delete at position 2 | Removes the alef alone. |

In «لِإِنْجَازِهِ» (also recorded) the first caret positions are 0, 2 and 4: before the lam, then between the lam
with its kasra and the alef with its kasra, then after both. Delete at position 0 removes the lam with its kasra;
at position 2 it removes the alef with its kasra.

The full explanation is in `docs/RULES.md`: [Lam-alef](docs/RULES.md#lam-alef) for the shapes,
[A worked line](docs/RULES.md#a-worked-line) and the parts after it for the caret, the mouse press, the arrow
keys and the selection on a line that has «لا», and [Delete and Backspace](docs/RULES.md#delete-and-backspace)
for deleting.

## What it is for

- **Use it as it is.** Give it text in typing order; get back text ready to be drawn from left to right.
- **Build a text box on it.** It computes where the caret is drawn, which position a mouse press means, where
  the arrow keys go, the selection rectangles, Home and End, and what Delete and Backspace remove.
- **Learn from it.** Every rule is explained, and the measurement tables show what a browser does in each case,
  so you know what users expect.
- **Change it safely.** It comes with 48,308 recorded test lines. A change in any rule shows at once.

## What the rules do

| Rule | What it does |
|---|---|
| Shaping | Picks the form of each letter (isolated, initial, medial, final) and joins lam with alef. Covers the letters that exist in the Unicode presentation-form blocks: the Arabic alphabet and the additional letters of Persian, Urdu and other languages. A letter that has no presentation form is left as it is. |
| Paragraph direction | Right-to-left when the first letter is Arabic. When it is not, still right-to-left if the text has more Arabic letters than other letters. |
| Line ordering | Orders Arabic, Latin words, numbers and brackets of one line for drawing from left to right. |
| Mirroring | Inside right-to-left text `(` is drawn as `)`, and the same for every character that has a mirrored picture. |
| Text box | Where the caret is drawn, which position a press maps to, where Left and Right go, selection rectangles, moving between lines, Home and End on a wrapped line. |
| Units | A letter with its marks is one stop for the arrows. Delete removes a letter with its marks; Backspace removes one mark at a time. Words, what a double-click selects, dragging word by word. |
| Undo history | A small undo and redo history that keeps the text and both ends of the selection. |
| Text shaped by another tool | Tells you that another tool already shaped the text, so that you show it as it is and do not order it again (with an experimental decoder that turns it back into typing order). |

## What is in the repository

| Path | Content |
|---|---|
| `src/ArabicRules/Core.cs` | All the rules. Taken unchanged from the code they were tested in, without the comments. |
| `src/ArabicRules/ArabicText.cs` | The documented entry points for displaying text. |
| `src/ArabicRules/TextUnits.cs` | The documented entry points for editing units. |
| `src/Optional/WindowsIcuBreaks.cs` | Optional, Windows only: takes the boundaries of characters and words from the ICU library that ships with Windows. |
| `examples/Example.cs` | The smallest example. |
| `tests/` | The test tool, 410 strings, the recorded results, and `run_tests.bat`. |
| [`docs/RULES.md`](docs/RULES.md) | Every rule explained, with examples. |
| [`docs/API.md`](docs/API.md) | Reference of every public member. |
| [`docs/chrome-measurements/`](docs/chrome-measurements/README.md) | 22 tables measured on real Chrome, how to read them, and where the rules agree and differ. |

## What is not here, and why

- **No fonts.** The font is yours to choose. It must contain the Arabic presentation forms
  (U+FB50 to U+FDFF and U+FE70 to U+FEFF).
- **No game files and no engine files.**
- **No installer, and no code that ties the rules to one particular program**, changes its files or reaches
  into its memory. Only the rules are here.
- **No run logs, no screenshots, no old reports.**
- **Rules that are not separated yet.** The original work has a second set of rules written against the types
  of one specific text component. They have not been separated from it, so they are not here.

<a name="quick-start"></a>

## Quick start

Add `Core.cs`, `ArabicText.cs` and `TextUnits.cs` to your project (C# 5 or later, any .NET; the project file
targets .NET Standard 2.0), or build `src/ArabicRules/ArabicRules.csproj`.

### 1. Show a string

```csharp
using ArabicRules;

string logical = "سلام (abc) 123";   // typed: seen lam alef meem, space, (abc), space, 123
bool rtl       = ArabicText.IsRightToLeft(logical);      // true
string shaped  = ArabicText.Shape(logical);              // joining forms, still in typing order
string visual  = ArabicText.ToVisual(logical);           // shaped, ordered and mirrored
```

| | Code points |
|---|---|
| `logical` (typing order) | `0633 0644 0627 0645 0020 0028 0061 0062 0063 0029 0020 0031 0032 0033` |
| `shaped` (typing order) | `FEB3 FEFC FEE1 0020 0028 0061 0062 0063 0029 0020 0031 0032 0033` |
| `visual` (drawing order, left to right) | `0031 0032 0033 0020 0028 0061 0062 0063 0029 0020 FEE1 FEFC FEB3` |

Draw `visual` as it is, from left to right, and align it to the right when `rtl` is true. Line breaks are kept,
and every line is ordered on its own. For text with markup tags in the Unity rich-text style (`<b>`, `<i>`,
`<size>`, `<color>`, `<material>`, `<quad>`) pass `true` as the second argument: the tags do not vote for the
direction and do not take part in the ordering. `Shape` keeps them; `ToVisual` leaves them out of its result.

### 2. Wrap the lines yourself

`ToVisual` orders the lines that are already in the text. When your renderer breaks long text into lines,
prepare the paragraph once and ask for each line after wrapping:

```csharp
BidiParagraph p = new BidiParagraph(text);        // p.Display has the same length and indices as the text
// ... measure and wrap p.Display with your own code, then for every line [start, end):
int[] order = p.VisualOrder(start, end);          // indices into p.Display, leftmost first
string line = p.VisualLine(start, end);           // or the characters themselves
```

`p.Display` keeps one character for every character you gave, so every index keeps its meaning: the alef of a
lam-alef pair becomes the zero-width placeholder U+200B. `p.Levels` holds the direction level of each character
(0 left-to-right, 1 right-to-left, 2 left-to-right inside right-to-left, which is what numbers and Latin words
get in an Arabic paragraph).

### 3. Editing units

Positions are indices into the text in typing order, counted in UTF-16 code units.

```csharp
string t = "مَرْحَبًا بك";   // letters with marks, a space, a word
bool[] stops = TextUnits.CaretStops(t);            // true at 0 2 4 6 8 9 10 11 12
int a, b;
TextUnits.ForwardDeleteRange(t, 0, out a, out b);  // [0, 2): the letter with its mark
TextUnits.BackwardDeleteRange(t, 2, out a, out b); // [1, 2): the mark alone
TextUnits.DoubleClickRange(t, 3, out a, out b);    // [0, 10): the word and the space after it
```

### 4. A whole text box

The functions whose names end in `Core` (`CaretXCore`, `IndexFromXCore396`, `MoveStepCore`,
`HighlightRunsCore`, `VerticalTargetCore` and the others) work on three arrays that your text box fills for a
line: the x of every character, its width, and its level. They answer where the caret is, which position is
under a press, where an arrow key goes and which rectangles a selection covers. [`docs/RULES.md`](docs/RULES.md)
explains the model and [`docs/API.md`](docs/API.md) lists every parameter.

### 5. Better boundaries (optional)

Without help the rules know that a letter goes with its marks, that a surrogate pair is one character, and that
a symbol goes with the variation selector after it. For the full Unicode boundaries, and for words in scripts
written without spaces, plug a provider:

```csharp
ArabicRules.Core.BreakProvider = ArabicRules.WindowsIcuBreaks.Breaks;   // needs icu.dll (Windows 10 version 1903 or later)
```

On other systems write a function with the same shape (text and kind in, one flag per boundary out) over the
library you have.

## Tests

On Windows run `tests\run_tests.bat`. It installs nothing: it uses the compiler that ships with Windows and
ends with `ALL TESTS PASSED`. With the .NET SDK, from the `tests` folder: `dotnet run -c Release -- verify vectors`.

- **48,308** recorded lines, all equal, on .NET Framework 4 and on .NET 10.
- **29,067** more checks of the two documented entry-point files against the rules they wrap.
- **What the tests prove.** The expected results were recorded from the original code the rules were tested in,
  and then replayed on this separated copy. They prove that separating the rules changed nothing, and they
  guard you when you change something. They do not prove conformance to the Unicode standard.
- One of the two vector files needs the Windows boundary provider and is skipped where it is not available.

## Known limits

These are practical rules, not a complete implementation of the Unicode standard. The main limits:

- Embeddings, overrides and isolates (RLE, LRE, RLO, LRO, LRI, RLI, FSI) are not applied. The marks LRM, RLM and ALM do work when a line is ordered, but they are not counted when the paragraph direction is decided.
- There are three direction levels only (0, 1 and 2). That covers Arabic with Latin words and numbers.
- The direction is decided once for the whole string you pass to a function.
- A bracket without a partner between two Arabic words (the smiley `:(` for example) is ordered differently
  from Chrome.
- A double-click splits a word at an apostrophe (`don't`) and at a number separator (`3.14`).
- A mark comes before its letter in the drawing-order string; where it is drawn depends on your font and renderer.
- Letters do not join across a markup tag.
- The functions share static work buffers. Call them from one thread.

The details are in [`docs/RULES.md`](docs/RULES.md). The comparison with Chrome, point by point, is in
[`docs/chrome-measurements/README.md`](docs/chrome-measurements/README.md).

## License and signature

Apache License 2.0. See [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE).

**Reem (7T2)**
