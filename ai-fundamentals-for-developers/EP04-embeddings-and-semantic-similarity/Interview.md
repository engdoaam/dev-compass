# Interview Questions

## Junior

هل الـ Embedding هو نفس الـ Token ID؟ لأ. الـ Token ID رقم تعريفي، لكن التضمين متجه رقمي بيمثل خصائص النص حسب النموذج.

**EN:** Is an embedding the same as a token ID? No. A token ID identifies a token; an embedding is a vector representing learned features.

## Mid-Level

ليه ممكن نفضل Cosine Similarity؟ لأنه بيركز على الاتجاه مش طول المتجه. لكن اختيار المقياس لازم يتناسب مع النموذج وطريقة تدريبه.

**EN:** Why use cosine similarity? It focuses on direction rather than magnitude. The metric must still fit the embedding model.

## Senior

لو البحث بيرجع مستندات قريبة لكنها غير مفيدة، نعمل إيه؟ نقيس الجودة بمجموعة أسئلة وإجابات معروفة، ونختبر عدد النتائج وحد القبول، ونراجع تقسيم المستندات قبل ما نغير النموذج.

**EN:** What if search returns similar but irrelevant documents? Evaluate labeled queries, test retrieval count and thresholds, and review chunking before switching models.
