import 'package:flutter/gestures.dart';
import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';

class Rejectundobanner extends StatefulWidget {
  final String namedoctor;
  final int seconds;
  final VoidCallback rejectUndo;
  final bool isRevoking;
  final bool isemergency;
  const Rejectundobanner({super.key, required this.seconds, required this.rejectUndo,  this.isRevoking=false,  this.isemergency=false, required this.namedoctor});

  @override
  State<Rejectundobanner> createState() => _RejectundobannerState();
}

class _RejectundobannerState extends State<Rejectundobanner> {
  @override
  Widget build(BuildContext context) {
    return  Container(
      decoration: BoxDecoration(
        color: Color(0xffFFFBEB),
        borderRadius: BorderRadius.circular(12)
      ),
      child: Padding(
        padding: const EdgeInsets.all(10),
        child: Column(
          children: [
            Container(
               width: double.infinity,
              padding: const EdgeInsets.all(8.0),
              decoration: BoxDecoration(
                color: Color(0xffffffff),
                borderRadius: BorderRadius.circular(8),
                boxShadow: [
                  BoxShadow(
                    offset: Offset(0, 2),
                    color: Color(0xff000000).withOpacity(.25),
                    blurRadius: 5
                  )
                ]
              ),
              
                child: IntrinsicHeight(
                  child: Row(
                    
                   crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      SvgPicture.asset('assets/images/icons/homescreen/Frame 1.svg'),
                      SizedBox(width: 8,),
                        Expanded(
                          child:  Column(
                           mainAxisAlignment: MainAxisAlignment.start,
                           crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                             Text(widget.isemergency?'تم إرسال البلاغ للإدارة للمراجعة': 'تم ${widget.isRevoking?'إلغاء وصول':'رفض طلب'} د. ${widget.namedoctor}.',style: TextStyle(color: Color(0xff0B192C),fontSize: 14)),
                             SizedBox(height: 2,),
                             Text( ' هل تريد التراجع؟',style: TextStyle(color: Color(0xff475569),fontSize: 12)),
                            ],
                          ),
                        ),
                      Align(
                        alignment: Alignment.bottomCenter,
                        child: ElevatedButton(
                                style: ElevatedButton.styleFrom(
                                  elevation: 0,
                                   tapTargetSize: MaterialTapTargetSize.shrinkWrap, 
                                  padding: const EdgeInsets.symmetric(vertical: 2, horizontal: 12),
                                  minimumSize:Size.zero,
                                  backgroundColor:Color(0xffF8FAFC),
                                  shape: RoundedRectangleBorder(side: BorderSide(color: Color(0xffCBD5E1),width: 1),borderRadius: BorderRadius.circular(4))),
                                onPressed:widget.rejectUndo,
                                child:   Text('تراجع' ,style: TextStyle(fontWeight:FontWeight.w400,fontSize: 12,color: Color(0xff475569) ),),),
                      )
                      
                                           ],
                  ),
                ),
              ),
            SizedBox(height: 10,),
            Text.rich(TextSpan(text: 'متبقي على إمكانية التراجع ' ,style: TextStyle(fontSize: 10,color: Color(0xff475569)),
            children: [TextSpan(text: '${widget.seconds} ثانية',style: TextStyle(color: Color(0xffB91C1C),decorationColor:Color(0xffB91C1C) ,decoration: TextDecoration.underline,),
            )]))
            
          ],
        ),
      ),
    );
  }
}