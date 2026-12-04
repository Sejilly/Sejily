import { FlashToast } from '@/components/labResults/FlashToast'

// TODO: صفحة سجل الفحوصات (F7.1) لسه هتتعمل.
// سيب <FlashToast /> عشان توست "تم إرسال الفحص بنجاح" يظهر بعد الإرسال من step2.
// وزرار "إرسال فحص جديد" لازم يروح على /lab-results/new-tests/step1.
export default function LabResultsPage() {
    return <FlashToast />
}
