import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/examcubit.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestmodel.dart';
import 'package:mobile/medical_checkups/pages/examination_details.dart';
import 'package:mobile/medical_checkups/widgets/typeexmanation.dart';

class MytestsCard extends StatelessWidget {
  final Mytestmodel item;
  const MytestsCard({super.key, required this.item});

  @override
  Widget build(BuildContext context) {
    
    return GestureDetector(
      onTap: () {
        Navigator.push(context, PageRouteBuilder(
                                      transitionDuration: const Duration(milliseconds: 300),
                                      reverseTransitionDuration: const Duration(milliseconds: 300),
                                      transitionsBuilder: (context, animation, secondaryAnimation, child) {
                                        return FadeTransition(
                                          opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                          child: child,);
                                          
                                      },
                                      pageBuilder:(_, __, ___){
                                        return BlocProvider(
                                        create:(context)=>Examcubit() ,
                                        child: ExaminationDetails(fileId: item.fileId,),);
                                        
                                      } ));
      },
      child: Padding(
      padding: EdgeInsets.only(bottom: 12),
      child: GestureDetector(
        child: AnimatedContainer( 
            width: double.infinity,
            curve: Curves.easeOut,
            duration:const Duration(milliseconds: 300),
            padding:const EdgeInsets.all(16),
            decoration: BoxDecoration(
              
              color:const Color(0xffffffff),
              borderRadius: BorderRadius.circular(12),
              border: Border.all(color: const Color(0xffE2E8F0),width: .75)
            , ),
            child: Column(
              children: [
                Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                        Typeexmanation(type: item.type=='Laboratory'?'تحاليل':'أشعة',),
                         Padding(padding:EdgeInsets.symmetric(vertical: 8),
                        child:Text(item.examName ,style: TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),),
                        Text(item.centerName,style: TextStyle(color: Color(0xff475569)),),
                        ],
                      ),
                    ),
                    const SizedBox(width: 8,),
                      SvgPicture.asset('assets/images/icons/accesspermissions/accesspermissions_icon.svg')
                
                  ],
                ),
                const Divider(height: 24,thickness: 1 ,color: Color(0xffE2E8F0),),
                IntrinsicHeight(
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceAround,
                    
                    children: [
                      Text('إجراء الفحص . ${Functionstimedate.dateslassh(item.procedureDate)}',style: TextStyle(color: Color(0xff475569),fontSize: 12),),
                     const VerticalDivider(width: 0,thickness: 1,color: Color(0xffE2E8F0),),
                      Text('أُضيف للسجل . ${Functionstimedate.dateslassh(item.addedToRecordAt)}',style: TextStyle(color: Color(0xff475569),fontSize: 12),),
                    ],
                  ),
                )
              ],
            ),
      ),
      )),
    );
  }
}