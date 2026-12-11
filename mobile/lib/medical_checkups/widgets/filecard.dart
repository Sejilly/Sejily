import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';

class Filecard extends StatelessWidget {
  final bool canresponce;
  final bool canload;
  final String filename;
  const Filecard({super.key, required this.canresponce, required this.canload, required this.filename});

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Container(
          padding:EdgeInsets.all(8),
          decoration: BoxDecoration(color: Color(0xffffffff),borderRadius: BorderRadius.circular(8)),
          child: SvgPicture.asset('assets/images/icons/medical_checkups/${canresponce?'avilable': 'loked'}_file-pdf.svg')),
        const SizedBox(width: 8,),
        Expanded(child: Text(filename,style: TextStyle(color: Color(canload?0xff0B192C:canresponce?0xff475569: 0xff94A3B8),decoration: canload? TextDecoration.underline:TextDecoration.none),)),
        if(!canresponce)
        SvgPicture.asset('assets/images/icons/medical_checkups/bx_lock.svg'),
        if(canload)
        Padding(
          padding: const EdgeInsets.only(right: 8),
          child: Container(
          padding: EdgeInsets.only(top: 4,bottom: 4,left: 4,right: 4),
           decoration: BoxDecoration(border: Border.all(color: Color(0xffCBD5E1)),borderRadius:BorderRadius.circular(8)),
           child: Row(children:
            [SvgPicture.asset('assets/images/icons/medical_checkups/codicon_download.svg'),
            SizedBox(width: 4,),
            Text('تحميل',style: TextStyle(color: Color(0xff0B192C)),)],),
          
          ),
        )
    
      ],
    );
  }
}