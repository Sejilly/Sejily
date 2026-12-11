import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/cubitstates/modelnormalrequist.dart';
import 'package:mobile/accesspermissions/pages/Emergencyrequistdetails.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/functionstimedate.dart';

class AccesspermissionsCard extends StatelessWidget {
   final Accesspermissionitem item;
   final String status;
   const AccesspermissionsCard({super.key, required this.item, required this.status});
 
     String _time(Accesspermissionitem i){
      switch (i.status){
        case 'Pending':
        final end=i.requestExpiresAt??i.sentAt.add(Duration(hours: 48));
        return Functionstimedate.remaningtext(end.difference(DateTime.now()));
        case 'Active':
        return Functionstimedate.datetostring(i.accessStartedAt??i.sentAt);
        case 'Expired':
        final close=i.closedAt??i.accessExpiresAt;
        return close!=null? 'أغلق ${Functionstimedate.datetostring(close)}': Functionstimedate.datetostring(i.sentAt);
        default:
        return Functionstimedate.datetostring(i.sentAt);

      }
     }
  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 16),
      child: GestureDetector(
         behavior: HitTestBehavior.opaque,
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
                                        return item.isEmergency?Emergencyrequistdetails(status: status,accessRequestId: item.requestId,):AccessrequestdetailsScreen(status: status,accessRequestId: item.requestId,);
                                        
                                      } ));
        },
        child: AnimatedContainer(
          width: double.infinity,
          
          curve: Curves.easeOut,
          duration:const Duration(milliseconds: 300),
          padding:const EdgeInsets.all(16),
          decoration: BoxDecoration(
            
            color:const Color(0xffffffff),
            borderRadius: BorderRadius.circular(12),
            border: Border(
              right: BorderSide(color: Color(item.status=='Active'? 0xff10B981:item.status=='Pending'?0xffF59E0B:item.status=='Expired'?0xff94A3B8:0xffEF4444),width: 3))
          ), 
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                padding:const EdgeInsets.symmetric(vertical: 4 ,horizontal: 8),
                decoration: BoxDecoration(color: Color(item.status=='Active'? 0xffD1FAE5:item.status=='Pending'?0xffFEF3C7:item.status=='Expired'?0xffE2E8F0:0xffFEE2E2),borderRadius: BorderRadius.circular(8)),
                child: Text(item.statusLabel!,style: TextStyle(color: Color(item.status=='Active'? 0xff047857:item.status=='Pending'?0xffD97706:item.status=='Expired'?0xff475569:0xffB91C1C),fontSize: 12),),),
               const SizedBox(height: 12,),
              Row(
                crossAxisAlignment: CrossAxisAlignment.end,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment:CrossAxisAlignment.start,
                      children: [
                       Text(item.doctorname ,style: const TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),
                      const SizedBox(height: 8,),
                       Text('${item.doctorspecialization} . ${item.workplacename} ',style: const TextStyle(color: Color(0xff475569)),),
                      const SizedBox(height: 8,),
                      Row(
                        children: [
                          Expanded(child:  Text(_time(item),style: const TextStyle(color: Color(0xff475569),fontSize: 12),)),
                          const SizedBox(width: 10,),
                          if(!(item.isEmergency&&(item.status=='Active')))
                          SvgPicture.asset('assets/images/icons/accesspermissions/accesspermissions_icon.svg')
        
                        ],
                      ),
                      if(item.isEmergency&&item.status=='Active')
                      const SizedBox(height: 8,),
                      if(item.isEmergency&&(item.status=='Active')&&item.isaccessemergency)
                      Container(
                        padding: const EdgeInsets.all(8),
                        decoration: BoxDecoration(color: const Color(0xffFEF2F2),borderRadius: BorderRadius.circular(8)),
                        child: Row(
                          children: [
                            const Expanded(child:  Text('دخول طوارئ بانتظار توثيقك',style: TextStyle(color: Color(0xffB91C1C),fontSize: 12),)),
                            const SizedBox(width: 10,),
                            SvgPicture.asset('assets/images/icons/accesspermissions/accesspermissions_icon.svg',colorFilter: const ColorFilter.mode(Color(0xffDC2626), BlendMode.srcIn),)
                                
                          ],
                        ),
                      )

        
                    ],),
                  )
                ],
               )
            ],
          ),
        ),
      ),
    );
  }
}