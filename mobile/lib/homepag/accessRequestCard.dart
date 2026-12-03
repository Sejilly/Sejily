import 'package:flutter/gestures.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/homepag/cubitstate/banner/cubit.dart';
import 'package:mobile/homepag/cubitstate/banner/states.dart';
import 'package:mobile/functionstimedate.dart';

class AccessRequestCard extends StatefulWidget {
  final VoidCallback fun;
  const AccessRequestCard({super.key, required this.fun});

  @override
  State<AccessRequestCard> createState() => _AccessRequestCardState();
}

class _AccessRequestCardState extends State<AccessRequestCard> {
 
  _opennotification({required int accessRequestId} ){Navigator.push(context, PageRouteBuilder(
                                      transitionDuration: const Duration(milliseconds: 300),
                                      reverseTransitionDuration: const Duration(milliseconds: 300),
                                      transitionsBuilder: (context, animation, secondaryAnimation, child) {
                                        return FadeTransition(
                                          opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                          child: child,);
                                          
                                      },
                                      pageBuilder:(_, __, ___){
                                        return AccessrequestdetailsScreen(accessRequestId: accessRequestId,) ; 
                                        
                                      } ));}
  @override
  Widget build(BuildContext context) {
    
    return BlocBuilder<Bannercubit,Bannerstates>(
        builder: (BuildContext context, Bannerstates state) { 
          if(state is! Bannerempty && state is Bannersuccess) {
            
      return Padding(
      padding: const EdgeInsets.symmetric(vertical: 15,horizontal: 24),
      child:Container(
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
                          Align(
                            alignment: Alignment.topCenter,
                            child: SvgPicture.asset('assets/images/icons/homescreen/Frame 1.svg')),
                          SizedBox(width: 8,),
                            Expanded(
                              child:  Column(
                               mainAxisAlignment: MainAxisAlignment.start,
                               crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                 const Text( 'طلب وصول ينتظر موافقتك!',style: TextStyle(color: Color(0xff0B192C),fontSize: 14)),
                                 const SizedBox(height: 2,),
                                 Text( ' دكتور ${state.doctorName} - ${state.workplaceName}',style: const TextStyle(color: Color(0xff475569),fontSize: 12)),
                                 const SizedBox(height: 2,),
                                 Text( Functionstimedate.remaningtext(state.remainingTime),style: const TextStyle(color: Color(0xffB91C1C),fontSize: 10)),
                                ],
                              ),
                            ),
                          Align(
                            alignment: Alignment.bottomCenter,
                            child: ElevatedButton(
                                    style: ElevatedButton.styleFrom(
                                       tapTargetSize: MaterialTapTargetSize.shrinkWrap, 
                                      padding: const EdgeInsets.symmetric(vertical: 2, horizontal: 12),
                                      minimumSize:Size.zero,
                                      backgroundColor:Color(0xff146851),
                                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(4))),
                                    onPressed:(){  _opennotification(accessRequestId: state.requestId);},
                                    child:   const Text('عرض' ,style: TextStyle(fontWeight:FontWeight.w400,fontSize: 12,color: Color(0xffFFFFFF) ),),),
                          )
                          
                                               ],
                      ),
                    ),
                  ),
                if(state.count>1)...[const SizedBox(height: 10,),
                Text.rich(TextSpan(text:(state.count==2)?'لديك طلب وصول آخر. ': 'لديك ${state.count-1} طلبات وصول أخرى. ',style: const TextStyle(fontSize: 10,color: Color(0xff475569)),
                children: [TextSpan(text: 'عرض الكل',style: const TextStyle(color: Color(0xff0B192C),decoration: TextDecoration.underline,),
                recognizer: TapGestureRecognizer()..onTap=(){
                  widget.fun();
                })]))]
                
              ],
            ),
          ),
        ));
        
          }
          return const SizedBox.shrink();},
      
    );
  }
}