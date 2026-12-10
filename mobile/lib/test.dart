/*{
  "examFileId": 41,
  "explanation": {
    "status": "Generated",
    "items": [
      {
        "observationId": 501,
        "text": "نسبة الهيموجلوبين أقل من المعدل الطبيعي المذكور في التقرير، وقد يرتبط ذلك بالأنيميا أو نقص بعض العناصر."
      }
    ],
    "overallSummary": "معظم المؤشرات واضحة، وهناك انخفاض ملحوظ في الهيموجلوبين يحتاج مراجعة الطبيب لتقييم السبب.",
    "disclaimer": "هذا الشرح للتوعية ولا يغني عن استشارة طبيبك",
    "generatedAt": "2026-12-06T10:20:00Z"
  },
  "explainButton": {
    "state": "Generated",
    "reasonCode": null,
    "message": null
  }
}
```[cite: 4]

### 2. شكل `explanation` لما البيانات غير كافية (`status: "InsufficientData"`):

```json
{
  "examFileId": 41,
  "explanation": {
    "status": "InsufficientData"
  },
  "explainButton": {
    "state": "Disabled",
    "reasonCode": "INSUFFICIENT_DATA",
    "message": "تعذر توليد الشرح لعدم كفاية البيانات، راجع ملف الـ PDF الأصلي."
  }
}
```[cite: 4]

### أهم الفروق اللي تهمك وإنتِ بتبني الـ Model في Flutter:
* **`items`**: قائمة فيها شرح لكل تحليل مرتبط بـ `observationId` و`text`، وبتكون فاضية `[]` في فحوصات الأشعة (`Radiology`) لأن شرح الأشعة بيتحط في `overallSummary`.
* **`overallSummary`**: الشرح العام أو الكامل (في الأشعة).
* **`disclaimer`**: نص التنويه الثابت اللي لازم يظهر تحت الشرح دايماً.
* **في حالة `InsufficientData`**: بيرجع حقل `status` بس داخل `explanation`، والرسالة بتيجي من `explainButton.message`[cite: 4].

تحبي نكتب له Dart Model جاهز بـ `fromJson` يغطي الحالتين (`Generated` و`InsufficientData`)*/