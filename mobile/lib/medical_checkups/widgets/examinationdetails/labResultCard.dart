import 'package:flutter/material.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';

class Labresultcard extends StatelessWidget {
  final LabResultitem item;
  final String? explain;
  const Labresultcard({super.key, required this.item, this.explain});
  List<InlineSpan>  unittrxt(String unit){
    final m=RegExp(r'^(.*?)\^(-?\d+)(.*)$').firstMatch(unit);
    if(m==null)
    {return [TextSpan(text:" ${item.unit}",style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,),)];}
    return [TextSpan(text:" ${m.group(1)}",style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,),),
    WidgetSpan(alignment: PlaceholderAlignment.top,
      child:Text("${m.group(2)}",style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,fontSize: 9.1),) ),
      if(m.group(3)!=null)
     TextSpan(text:"${m.group(3)}",style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,),), ];
  }

  @override
  Widget build(BuildContext context) {
    final level=item.flag;
    return Container(
      
      padding: const EdgeInsets.only(right: 3),
      decoration: BoxDecoration(boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(.25),blurRadius: 1)],borderRadius: BorderRadius.circular(8),gradient: LinearGradient( colors: [Color(0xff2B6CB0),Color(0xff25816A)])),
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: 12,horizontal: 8),
        decoration: BoxDecoration(borderRadius: BorderRadius.circular(8),color: const Color(0xffffffff)),
        child: Column(
          children:  [
            Column(
              children: [
                Row(
                  children: [
                    Expanded(child: Text(item.name,style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),)),
                    Text.rich( textDirection: TextDirection.ltr,
                      TextSpan(text:  item.value,style: const TextStyle(color: Color(0xff475569),fontSize: 12,fontWeight: FontWeight.w400),
                    children: [
                      if(item.unit!=null)
                     ... unittrxt(item.unit!) ]))
                  ],
                ),
                const SizedBox(height: 8,),
              
                Row(
                  children: [
                    
                    Expanded(child:Text(item.referenceRange!=null?'المدى المرجعي: ${item.referenceRange}':'',style: const TextStyle(color: Color(0xff475569),fontSize: 12),) ,),
                    if(item.referenceRange!=null)
                    const SizedBox(width: 12,),
                    
                    Container(
                      padding: const EdgeInsets.symmetric(vertical: 4,horizontal: 8),
                      decoration: BoxDecoration(color: Color(level=='High'?0xffFEF2F2:level=='Normal'?0xffECFDF5:level=='Low'?0xffF0F5F9:0xffF1F5F9),borderRadius: BorderRadius.circular(8)),
                      child: Text(level=='High'?'مرتفع':level=='Normal'?'طبيعي':level=='Low'?'منخفض':'غير محدد',style: TextStyle(color: Color(level=='High'?0xffB91C1C:level=='Normal'?0xff059669:level=='Low'?0xff2B6CB0:0xff64748B),fontWeight:level=='Undetermined' ?FontWeight.w600:FontWeight.w400,fontSize: 12),),
                    )
                    ],
                )
              ],
            ),
            if(explain!=null)
            Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const SizedBox(height: 12,),
                const Divider(thickness: 0.5,color: Color(0xffE2E8F0),),
            Text(explain!,style: const TextStyle(color: Color(0xff475569),fontSize: 12),)
              ],
            ),
            
          ],
        ),
      ),
    );
  }
}