# Interview Questions

## Junior

إيه الفرق بين Timeout وRetry؟ الـ Timeout بيحدد وقت الانتظار، أما الـ Retry فهي محاولة جديدة عند فشل مؤهل. وبنحط حدود لكل محاولة وللرحلة كلها.

**EN:** What is the difference between timeout and retry? Timeout bounds waiting, while retry starts a new attempt after an eligible failure. Set limits per attempt and for the full journey.

## Mid-Level

لو الخدمة رجعت 429 ومعاها Retry-After، تتصرف إزاي؟ لو الإعادة مسموحة نحترم الـ Header الصالح. لو مش هيلحق الوقت، نقف من غير محاولة بدري. ولو مفيش Header صالح، نستخدم Backoff محدود ونحترم الإلغاء.

**EN:** If the service returns 429 with Retry-After, how do you respond? If replay is allowed, honor a valid header. If it cannot fit, stop without retrying early. Without a valid header, use bounded backoff and respect cancellation.

## Senior

طلب POST عمل Timeout. هل ينفع نعيده؟ لأ، الطلب الأول ممكن يكون اتنفّذ. نراجع الـ Contract وضمانات الـ Idempotency والـ Side Effects والتكلفة. لو مفيش ضمان، ما نعيدش. وحتى مع الضمان، نحدد الوقت والعدد ونحترم الإلغاء.

**EN:** A POST request timed out. Can we repeat it? No, the first request might have completed. Check the contract, idempotency guarantees, side effects and costs. Without a guarantee, do not replay. With one, still bound time and attempts and honor cancellation.
