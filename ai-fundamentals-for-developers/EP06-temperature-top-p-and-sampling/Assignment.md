# Assignment

خلي Temperature و Top P وعدد العينات Parameters. شغل ألف عينة وقارن التكرارات بالنسب النظرية. اختبر كمان Top P واحد، ومجموع الاحتمالات، والقيم غير الصالحة. البذرة الثابتة هنا للتجربة المحلية، مش ضمان لتكرار ردود أي API.

**EN:** Parameterize temperature, top-p and sample count. Run 1,000 draws and compare frequencies with theoretical probabilities. Test top-p 1, the probability sum and invalid inputs. A fixed seed here is for the local experiment, not a guarantee of repeatable API responses.

## Bonus Challenge

لو أربع درجات متساوية و Top P نص، كام مرشح محتاجين؟ اتنين، كل واحد كان احتماله ربع. ولما الدرجات تتساوى، استخدم معيار ثابت زي ترتيب التوكن عشان الاختيار بين المرشحين يبقى واضح.

**EN:** With four equal logits and top-p 0.5, how many candidates remain? Two, each originally at 25%. Use a stable tie-breaker such as token order.

Try first, then see the [suggested solution](SourceCode/Assignment_Solution.md).
