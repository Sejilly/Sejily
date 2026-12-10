import 'package:flutter/material.dart';
import 'package:mobile/button.dart';

Future< bool?> buttonsheet(context,{required String namedoctor, bool isaccepted=false,bool isemergency=false,bool examination=false}){
return showModalBottomSheet<bool>(
  context: context,
  isScrollControlled: true,
  backgroundColor: Colors.transparent,
   builder: (BuildContext){
  return Container(
    width: double.infinity,
    
    padding: const EdgeInsets.symmetric(horizontal: 24 ,vertical: 20),
   
    decoration: const BoxDecoration(
      
      color: Color(0xffffffff),
      borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
    ),
    child:  Column(
      mainAxisSize: MainAxisSize.min,
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(examination?'هل أنت متأكد أن الفحص لا يخصك؟':   isemergency?'سيتم إرسال سجل الوصول للإدارة للمراجعة.' :isaccepted? 'إلغاء وصول د. $namedoctor إلى سجلك؟':'رفض طلب وصول د. $namedoctor؟',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),textAlign: TextAlign.start,),
        SizedBox(height: 12,),
        Text(examination?'لن يُضاف هذا الملف إلى سجلك ولن يُتاح فتحه، وسيتم إشعار الطبيب أو المركز. هذا القرار نهائي ولا يؤثر على باقي الملفات المرسلة.':isemergency?'سيتم مراجعة دخول غير معلوم للطبيب د. $namedoctor. سيتم رفعه للإدارة للتحقق': 'سيتم إعلام الطبيب ${isaccepted?'بإلغاء الوصول':'بعدم الموافقة '} ولن يتمكن من الوصول إلى سجلك. يمكنك التراجع خلال 90 ثانية بعد تأكيد الرفض.',style: TextStyle(color: Color(0xff475569)),),
        SizedBox(height: 24,),
        Buttonn(width: double.infinity, text:examination? 'تأكيد أنه لا يخصني':isemergency?'تأكيد التبليغ':isaccepted?'تأكيد إلغاء الوصول': 'تأكيد الرفض',isregectedbottun: true, onPressed: (){Navigator.pop(context,true);},),
        SizedBox(height: 12,),
        Buttonn(width: double.infinity, text: 'إلغاء',backcolor: false, onPressed: (){Navigator.pop(context,false);},),

        
 

      ],
    ),
  );
});
}