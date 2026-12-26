# Interview Questions

## Junior

إيه الفرق بين إن تطبيقنا يعمل AI Integration، وبين إننا ندرّب Model بنفسنا؟ الـ Integration بيخلّي التطبيق يتواصل مع خدمة نموذج جاهز عشان ينفّذ Inference. أما الـ Training فبيغيّر أوزان النموذج بالتعلم من بيانات. وفي الديمو ده مفيش Inference حقيقي، لأن الـ Mock بيرجّع رد ثابت.

**EN:** What is the difference between integrating AI and training a model? Integration lets the app call a hosted, already trained model for inference. Training changes the model's weights by learning from data. This demo performs no real inference: the mock returns a fixed reply.

## Mid-Level

ليه نستخدم Typed HttpClient ونحقنه بدل ما ننشئ واحد جديد مع كل طلب؟ عشان إعدادات الـ HTTP تبقى في مكان واحد، والـ Factory تدير عمر الـ Handlers، ونقدر نبدّل الـ Handler في الاختبار. وناخد بالنا إن الـ Typed Client ما يتخزنش جوه Singleton عمره طويل.

**EN:** Why inject a typed HttpClient instead of creating one per request? HTTP settings stay in one place, the factory manages handler lifetimes, and tests can swap the handler. Do not capture a typed client inside a long-lived singleton.

## Senior

لو الـ API رجعت 503، أو الـ Caller لغى الطلب، هل نعالج الاتنين بنفس الطريقة؟ لأ. الـ 503 حالة فشل أبلغتنا بيها الخدمة، وممكن ندرس لها Retry محدود. لكن الإلغاء قرار لازم نحترمه، من غير ما نكرر الطلب. وفي الحالتين ما نعرضش نتيجة نجاح من طلب ما كملش.

**EN:** Should a 503 and a caller cancellation be handled the same way? No. A 503 is a failure reported by the service, and a bounded retry may be considered. Cancellation is a decision to honor, not a fault to retry. In both cases, never show success for an unfinished request.
