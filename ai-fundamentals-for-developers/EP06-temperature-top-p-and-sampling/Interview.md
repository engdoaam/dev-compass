# Interview Questions

## Junior

هل Temperature بتغير أوزان النموذج؟ لأ، بتغير توزيع الاحتمالات وقت التوليد، لما النموذج بيدعم الإعداد ده.

**EN:** Does temperature change model weights? No. It changes the generation distribution when the setting is supported.

## Mid-Level

إيه الفرق بين Top K و Top P؟ الأول بيحدد عدد ثابت من المرشحين، والتاني بيحدد مجموعة حسب مجموع الاحتمالات، فعددها ممكن يتغير.

**EN:** How does top-k differ from top-p? Top-k keeps a fixed number of candidates, while top-p keeps enough cumulative mass, so its size can vary.

## Senior

هل Temperature صفر تضمن نتيجة ثابتة وصحيحة في كل تشغيل؟ لأ. دعم الإعداد، وتغييرات النموذج والبنية التنفيذية ممكن تأثر على التكرار، وأعلى احتمال مش بالضرورة الإجابة الصح. لازم نتحقق من النتيجة بشكل مستقل.

**EN:** Does temperature zero guarantee a reproducible and correct result? No. Setting support, model changes and execution infrastructure can affect reproducibility, and the most probable answer need not be correct. Validate independently.
