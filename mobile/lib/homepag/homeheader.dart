import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/auth/cubitstates.dart/cubite.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/notification/cubitstates/cubit.dart';
import 'package:mobile/notification/pages/notificationsScreen.dart';

class Homeheader extends StatefulWidget {
  const Homeheader({super.key});

  @override
  State<Homeheader> createState() => _HomeheaderState();
}

class _HomeheaderState extends State<Homeheader> {
 
  @override
  Widget build(BuildContext context) {
    String? name=context.select((Cubiteauth c)=>c.activename);
   
     bool isnotread=context.select((Notificationcubit c)=>c.unreadcount)>0;
    return Container(
      
      decoration: BoxDecoration(
        color: Color(0xffffffff),
        boxShadow: [
        BoxShadow(
          color: Color(0xff000000).withOpacity(0.05),
           blurRadius: 15,
           spreadRadius: 0,
        )
        ]
      ),
      child: Padding(
        padding: const EdgeInsets.only(bottom:12,top: 10,right: 24,left: 24 ),
        child: Row(
          children: [
            SvgPicture.asset('assets/images/icons/homescreen/Sejilly Logo - Light 1.svg' ,),
            SizedBox(width: 16,),
             Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if(name!=null)
                Text.rich(TextSpan(text: 'مرحباً،  $name',style: const TextStyle(color: Color(0xff0B192C),fontSize: 16)
                  ,)),
                  SizedBox(height: 2,),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.end,
                    children: [
                    const Text('تبديل الحساب',style: TextStyle(color: Color(0xff475569),fontSize: 12),),
                    const SizedBox(width: 4,),
                    SvgPicture.asset('assets/images/icons/homescreen/akar-icons_chevron-down.svg')
                  ],),
              ],
            ),
            const Spacer(),
            TextButton(onPressed: (){context.read<Cubiteauth>().logout();Navigator.pushAndRemoveUntil(context, MaterialPageRoute(builder: (_)=>const AuthTypeScreen()), (route)=>false);}, child: Text('تسجيل خروج',style: TextStyle(color: Color(0xff334155)),)),
            GestureDetector(
              onTap:(){
                Navigator.push(context, PageRouteBuilder(
                  transitionDuration: Duration(milliseconds: 300),
                  reverseTransitionDuration: Duration(milliseconds: 300),
                  transitionsBuilder: (context, animation, secondaryAnimation, child) {
                    return FadeTransition(
                      opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                      child: child,);
                      
                  },
                  pageBuilder:(BuildContext, Animation, Animationn){
                    return NotificationsScreen();
                    
                  } ));
              } ,
              child: Container(
                width: 38,
                height: 38,
                alignment: Alignment.center,
                decoration: BoxDecoration(
                  border: Border.all(color: Color(0xffE2E8F0)),
                  borderRadius: BorderRadius.circular(25)),
                  child: SvgPicture.asset( isnotread? 'assets/images/icons/homescreen/clarity_notification-outline-badged.svg':'assets/images/icons/homescreen/clarity_notification-line.svg'),
              ),
            ) 
              
          
          ],
        ),
      ),
    );
  }
}