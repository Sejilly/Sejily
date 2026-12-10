import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/medical_checkups/cubitstates/verticationpage/verticationpagecubit.dart';
import 'package:mobile/medical_checkups/pages/verticationpage.dart';

class IncomingExaminationsItemCard extends StatelessWidget {
  final String title;
  final DateTime date;
  final bool iswating,isnotrelevant,isadded,isexpired;
  final int fileId,submissionId;

  const IncomingExaminationsItemCard({required this.fileId,super.key, required this.iswating, required this.isnotrelevant, required this.isadded, required this.title, required this.date, required this.isexpired, required this.submissionId,});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: () {
        if(iswating)
         { Navigator.push(context, PageRouteBuilder(
                                      transitionDuration: const Duration(milliseconds: 300),
                                      reverseTransitionDuration: const Duration(milliseconds: 300),
                                      transitionsBuilder: (context, animation, secondaryAnimation, child) {
                                        return FadeTransition(
                                          opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                          child: child,);
                                          
                                      },
                                      pageBuilder:(_, __, ___){
                                        return BlocProvider(create: (context)=>Verticationpagecubit(),child: Verticationpage(fileId:fileId,submissionId: submissionId,),);
                                        
                                      } ));}
      },
      child: Container(
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(
          color: const Color(0xffffffff),
          borderRadius: BorderRadius.circular(8)
        ),
        child:  Row(children: [
          Expanded(
           child:  Padding(
              padding: EdgeInsets.only(left: 20.0),
              child:  Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(title,style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),),
                  SizedBox(height: 8,),
                  Text('تاريخ إجراء الفحص . ${Functionstimedate.dateslassh(date)}',style: TextStyle(color: Color(0xff475569),fontSize: 12),),
              
                ],
              ),
            ),
         ),
           const SizedBox(width: 8,),
           AnimatedContainer(
                       duration: const Duration(milliseconds: 300),
                       curve: Curves.easeOut,
                       padding:const EdgeInsets.symmetric(vertical: 4 ,horizontal: 8),
                       decoration: BoxDecoration(color: Color(isexpired?0xffF1F5F9 :isadded?0xffECFDF5:isnotrelevant?0xffFEF2F2:0xffFFFBEB),borderRadius: BorderRadius.circular(8)),
                       
                       child: Text(isexpired?'منتهية':isadded?'أُضيف للسجل':isnotrelevant?'لا تخصني':'بانتظار قرارك',style: TextStyle(color: Color(isexpired?0xff475569 :isadded?0xff059669:isnotrelevant?0xffB91C1C:0xffD97706),fontSize: 12),),),
                       const SizedBox(width: 8,),
                       SvgPicture.asset('assets/images/icons/accesspermissions/accesspermissions_icon.svg',colorFilter: ColorFilter.mode(Color( 0xff94A3B8).withOpacity(isexpired||isnotrelevant?0.30:1), BlendMode.srcIn),)
      
        ],),
      ),
    );
  }
}