import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/cubit.dart';
import 'package:mobile/accesspermissions/widgets/accesspermissions_card.dart';
import 'package:mobile/navigationbar.dart';

class AccessrequestdetailsHeadder extends StatelessWidget {
  final bool isregected,isaccepted,isexpired;
  final String status;
  const AccessrequestdetailsHeadder({super.key,required this.isregected, required this.isaccepted, required this.isexpired, required this.status});

  @override
  Widget build(BuildContext context) {
    return  Container(
                alignment: Alignment.center,
                  decoration: BoxDecoration(
                    color: Color(0xffffffff),boxShadow: [BoxShadow(color: Color(0xff000000).withOpacity(0.05),blurRadius: 15,spreadRadius: 0)]),

      child: Expanded(
        
        child: Padding(
          padding: const EdgeInsets.only(bottom:  12,top: 20 ,right:24,left: 24 ),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Row(
                        children: [
                          GestureDetector(
                            onTap:(){
                          context.read<Accesspermissionscubit>().load(status);
                          if(Navigator.canPop(context)){Navigator.pop(context);}
                          else{Navigator.pushAndRemoveUntil(context,MaterialPageRoute(builder: (_)=>Navigationbar()), (route)=>false);}
                                            } ,
                           
                              child: SvgPicture.asset('assets/images/icons/homescreen/eva_arrow-back-outline.svg')),
                                                  SizedBox(width: 16,),
                      Text('تفاصيل طلب الوصول',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),),
        
                        ],
        
                      ),
          
                     
                      AnimatedContainer(
                       duration: const Duration(milliseconds: 300),
                       curve: Curves.easeOut,
                       padding:const EdgeInsets.symmetric(vertical: 4 ,horizontal: 8),
                       decoration: BoxDecoration(color: Color(isexpired?0xffE2E8F0 :isaccepted?0xffD1FAE5 :isregected?0xffFEE2E2 :0xffFEF3C7),borderRadius: BorderRadius.circular(8)),
                       
                       child: Text(isexpired?'منتهية':isaccepted?'نشطة':isregected ?'لم تُقبَل':'معلقة',style: TextStyle(color: Color(isexpired?0xff475569:isaccepted?0xff047857:isregected?0xffB91C1C: 0xffD97706),fontSize: 12),),),
          
                    ],
                  ),
        ),
      ),
    );
  }
}