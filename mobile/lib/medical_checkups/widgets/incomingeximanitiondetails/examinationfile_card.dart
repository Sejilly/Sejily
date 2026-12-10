import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/medical_checkups/widgets/filecard.dart';

class ExaminationfileCard extends StatelessWidget {
  final bool notresponce;
  final String filename;
  
  const ExaminationfileCard({super.key, required this.notresponce, required this.filename,});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: EdgeInsets.symmetric(horizontal: 14,vertical: 16),
      decoration: BoxDecoration(color: Colors.white,borderRadius: BorderRadius.circular(8),border: Border.all(color: Color(0xffE2E8F0),width: .5)),
      child:  Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('ملف الفحص',style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,fontSize: 16),),
          
           Padding(
            padding: EdgeInsets.symmetric(vertical: 12),
            child: Container(
              padding: EdgeInsets.only(top: 12 ,right: 12,bottom: 12,left: 16),
              decoration: BoxDecoration(color: const Color(0xffF8FAFC),border:notresponce? Border.all(color: Color(0xffE2E8F0),width: .75):null,borderRadius: BorderRadius.circular(8)),
              child: Filecard(filename:filename,canresponce: !notresponce, canload: false,)),
          ),
          if(notresponce)
          Row(
            children: [
              SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/bx_error-circle.svg'),
              const SizedBox(width: 8,),
              const Expanded(child: Text( 'تنويه: يمكنك مراجعة بيانات الفحص أولًا، وبعد تأكيد أنه يخصك سيُتاح فتح الملف وتحميله داخل سجلك.',style: TextStyle(color: Color(0xff475569),fontSize: 12),))
            ],
          )
        ],
      ),
    );
  }
}