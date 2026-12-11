import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/navigationbar.dart';

class ExaminationDetailsHeader extends StatelessWidget {
  final bool isaccepted,isexpired,hiddenstatus;
  final String pagename;
  
  const ExaminationDetailsHeader({super.key,  this.isaccepted=false,  this.isexpired=false, required this.pagename,  this.hiddenstatus=false});

  @override
  Widget build(BuildContext context) {
    return  Container(
                alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: const Color(0xffffffff),boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(0.05),blurRadius: 15,spreadRadius: 0)]),

      child: Padding(
        padding: const EdgeInsets.only(bottom:  12,top: 20 ,right:24,left: 24 ),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Row(
                      children: [
                        GestureDetector(
                          onTap:(){
                        
                        if(Navigator.canPop(context)){Navigator.pop(context);}
                        else{Navigator.pushAndRemoveUntil(context,MaterialPageRoute(builder: (_)=>Navigationbar()), (route)=>false);}
                                          } ,
                         
                            child: SvgPicture.asset('assets/images/icons/homescreen/eva_arrow-back-outline.svg')),
                                                SizedBox(width: 16,),
                    Text(pagename,style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),),
      
                      ],
      
                    ),
        
                   if(!hiddenstatus)
                    AnimatedContainer(
                     duration: const Duration(milliseconds: 300),
                     curve: Curves.easeOut,
                     padding:const EdgeInsets.symmetric(vertical: 4 ,horizontal: 8),
                     decoration: BoxDecoration(color: Color(isexpired?0xffE2E8F0 :isaccepted?0xffD1FAE5 :0xffFEF3C7),borderRadius: BorderRadius.circular(8)),
                     
                     child: Text(isexpired?'منتهية':isaccepted?'أُضيف للسجل':'بانتظار قرارك',style: TextStyle(color: Color(isexpired?0xff475569:isaccepted?0xff047857: 0xffD97706),fontSize: 12),),),
        
                  ],
                ),
      ),
    );
  }
}