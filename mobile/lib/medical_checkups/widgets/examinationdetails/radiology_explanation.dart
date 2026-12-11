import 'package:flutter/material.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';

class RadiologyExplanation extends StatelessWidget {
  
  final ExamDetails item;
  const RadiologyExplanation({super.key, required this.item});
  TextDirection _textDecoration(BuildContext context,String text){
    var match=RegExp(r'[\u0600-\u06FF\u0750-\u077F\u08A0-\u08FF]').firstMatch(text);
    if(match!=null)
    {return TextDirection.rtl;}
     match=RegExp(r'[a-zA-z]').firstMatch(text);
     if(match!=null){
      return TextDirection.ltr;
     }
     return Directionality.of(context);

  }

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
      Container(
      padding: const EdgeInsets.only(right: 3),
      decoration: BoxDecoration(boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(.25),blurRadius: 1)],borderRadius: BorderRadius.circular(8),gradient: LinearGradient( colors: [Color(0xff2B6CB0),Color(0xff25816A)])),
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: 12,horizontal: 8),
        decoration: BoxDecoration(borderRadius: BorderRadius.circular(8),color: const Color(0xffffffff)),
        child: Row(
          children: [
            const Text('الجزء المفحوص',style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),),
            const SizedBox(width: 8,),
            if(item.radiology!=null )
            Expanded(child: Text(item.radiology?.bodyPart??'',style: const TextStyle(color: Color(0xff475569),fontSize: 12,),textAlign: TextAlign.end,))
          ],
        ),)
        ),
        const SizedBox(height: 16,),
        Container(
      padding: const EdgeInsets.only(right: 3),
      decoration: BoxDecoration(boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(.25),blurRadius: 1)],borderRadius: BorderRadius.circular(8),gradient: LinearGradient( colors: [Color(0xff2B6CB0),Color(0xff25816A)])),
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: 12,horizontal: 8),
        decoration: BoxDecoration(borderRadius: BorderRadius.circular(8),color: const Color(0xffffffff)),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('الاستنتاج الأصلي',style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),),
            const SizedBox(width: 8,),
            if(item.radiology!=null )
            Text(item.radiology?.impression??'',style: const TextStyle(color: Color(0xff475569),fontSize: 12,),textDirection: _textDecoration(context, item.radiology?.impression??''),)
          ],
        ),)
        ),
        if(item.explanation!=null&&item.explanation?.status=='Generated')
         const SizedBox(height: 16,),
         if(item.explanation!=null&&item.explanation?.status=='Generated')
        Container(
      padding: const EdgeInsets.only(right: 3),
      decoration: BoxDecoration(boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(.25),blurRadius: 1)],borderRadius: BorderRadius.circular(8),gradient: LinearGradient( colors: [Color(0xff2B6CB0),Color(0xff25816A)])),
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: 12,horizontal: 8),
        decoration: BoxDecoration(borderRadius: BorderRadius.circular(8),color: const Color(0xffffffff)),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('شرح الفحص',style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),),
            const SizedBox(width: 8,),
            Text(item.explanation?.overallSummary ??'',style: const TextStyle(color: Color(0xff475569),fontSize: 12,),)
          ],
        ),)
        )
      ],
    );
  }
}