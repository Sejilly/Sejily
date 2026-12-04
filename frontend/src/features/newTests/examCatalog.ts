export type ExamType = "Analysis" | "Radiology";

export const EXAM_TYPE_OPTIONS: Array<{ value: ExamType; label: string }> = [
  { value: "Analysis", label: "تحاليل طبية" },
  { value: "Radiology", label: "أشعة" },
];

export const LAB_EXAM_NAMES: string[] = [
  "صورة دم كاملة (CBC)",
  "سرعة الترسيب (ESR)",
  "زمن وحالة السيولة (PT / INR)",
  "بروتين التفاعل C-النشط (CRP)",
  "السكر التراكمي (HbA1c)",
  "سكر صائم (Fasting Blood Glucose)",
  "تحليل الدهون الشامل (Lipid Profile)",
  "الدهون الثلاثية (Triglycerides)",
  "الكوليسترول النافع (HDL)",
  "الكوليسترول الضار (LDL)",
  "إنزيمات الكبد (ALT / AST)",
  "الصفراء بالدم (Bilirubin Total & Direct)",
  "وظائف الكلى - الكرياتينين (Creatinine)",
  "وظائف الكلى - البولينا (Urea / BUN)",
  "حامض البوليك / النقرس (Uric Acid)",
  "هرمون الغدة الدرقية (TSH)",
  "هرمون الغدة الدرقية الحر (Free T4)",
  "فيتامين د (Vitamin D - 25-OH)",
  "فيتامين ب12 (Vitamin B12)",
  "مخزون الحديد (Ferritin)",
  "نسبة الحديد بالدم (Serum Iron)",
  "هرمون الحليب / البرولاكتين (Prolactin)",
  "تحليل بول كامل (Urine Analysis)",
  "تحليل براز كامل (Stool Analysis)",
  "فحص فيروس سي (HCV Ab)",
  "فحص فيروس بي (HBsAg)",
  "مزرعة وحساسية (Culture & Sensitivity)",
  "تحليل حمل بالدم الرقمي (Beta-hCG Quantitative)",
  "تحليل حمل بالدم كيفي (hCG Qualitative)",
  "فصيلة الدم وعامل ريسوس (Blood Group & Rh Factor)",
  "مسح الأجسام المضادة للريساس (Indirect Coombs Test)",
  "تحليل السكر أثناء الحمل (GTT - Glucose Tolerance Test)",
  "فحص البول والزلال للحامل (Urine Protein / Albumin)",
  "مجموعة تحاليل تورش للمعديات (TORCH Panel)",
  "فحص داء القطط / التوكسبلازما (Toxoplasma IgG / IgM)",
  "فحص الحصبة الألمانية (Rubella IgG / IgM)",
  "الفحص الثنائي/الثلاثي لتشوهات الجنين (Double / Triple Screen Test)",
  "فحص الحمض النووي للجنين بالدم (NIPT - Non-Invasive Prenatal Testing)",
  "مستضد البروستاتا النوعي الكلي (Total PSA)",
  "مستضد البروستاتا النوعي الحر (Free PSA)",
  "هرمون الذكورة الكلي (Total Testosterone)",
  "هرمون الذكورة الحر (Free Testosterone)",
  "الهرمون المنشط للحوصلة (FSH)",
  "الهرمون الملوتن (LH)",
  "هرمون الاستراديول (Estradiol - E2)",
  "تحليل السائل المنوي الكامل (Semen Analysis)",
];

export const RADIOLOGY_EXAM_NAMES: string[] = [
  "أشعة عادية / سينية (X-Ray)",
  "موجات فوق صوتية / سونار (Ultrasound)",
  "دوبلر ملون (Color Doppler)",
  "أشعة مقطعية (CT Scan)",
  "رنين مغناطيسي (MRI)",
  "ماموجرام / أشعة الثدي (Mammogram)",
  "إيكو / موجات على القلب (Echocardiogram)",
  "مسح ذري (PET / Bone Scan)",
  "أشعة بالصبغة (Fluoroscopy / Contrast)",
  "قياس هشاشة عظام (DEXA Scan)",
];

export const EXAM_SUGGESTIONS: Array<{ label: string; type: ExamType }> = [
  ...LAB_EXAM_NAMES.map((label) => ({ label, type: "Analysis" as const })),
  ...RADIOLOGY_EXAM_NAMES.map((label) => ({ label, type: "Radiology" as const })),
];

export const examTypeLabel = (t: ExamType | "") =>
  EXAM_TYPE_OPTIONS.find((o) => o.value === t)?.label ?? "";

export function normalizeExamText(s: string) {
  return s
    .normalize("NFKD")
    .replace(/[\u064B-\u065F\u0670\u0640]/g, "")
    .replace(/[أإآ]/g, "ا")
    .replace(/ى/g, "ي")
    .replace(/ة/g, "ه")
    .toLowerCase()
    .replace(/\s+/g, " ")
    .trim();
}

export function findExamSuggestion(name: string) {
  const n = normalizeExamText(name);
  return n ? EXAM_SUGGESTIONS.find((s) => normalizeExamText(s.label) === n) : undefined;
}
