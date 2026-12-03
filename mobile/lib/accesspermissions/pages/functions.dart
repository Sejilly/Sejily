import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/state.dart';

String _actionmassege(Actionaccess Action){
  switch (Action){
    case Actionaccess.conflict:return 'تغيرت حالة الطلب  تم تحديث الصفحه';
    case Actionaccess.expired:return 'انتهت مهلة هذا الطلب';
    case Actionaccess.baddata :return 'البيانات ناقصه أو غير صحيحة';
    case Actionaccess.noInternet:return 'تحقق من الاتصال بالانترنت';
    case Actionaccess.wrongpolicy :return 'ليس لديك صلاحية لهذا الإجراء';
    case Actionaccess.unauthorized:return  'انتهت الجلسة، سجلي الدخول من جديد';
    default :return 'حدث خطأ حاول مرة أخرى';
  }
}