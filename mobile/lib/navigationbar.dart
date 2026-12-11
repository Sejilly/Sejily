import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/pages/accesspermissions_screen.dart';
import 'package:mobile/auth/pages/guardian_signup/guardian_signup.dart';
import 'package:mobile/homepag/cubitstate/banner/cubit.dart';
import 'package:mobile/homepag/homeScreen.dart';
import 'package:mobile/main.dart';
import 'package:mobile/medical_checkups/pages/medical_checkups_screen.dart';
import 'package:mobile/notification/cubitstates/cubit.dart';
import 'package:mobile/notification/push_service.dart';



class Navigationbar extends StatefulWidget {
  final int currentindex;
  final bool isnotification;
  final int?submissionId;
   const Navigationbar({this.isnotification=false,this.submissionId ,this.currentindex=0, super.key});

  @override
  State<Navigationbar> createState() => _NavigationbarState();
}

class _NavigationbarState extends State<Navigationbar> {
  late int currentindex;
  int index=0;
  @override
  void initState() {
     super.initState();
    // TODO: implement initState
    final n=context.read<Notificationcubit>();
    final banner=context.read<Bannercubit>();
    currentindex=widget.currentindex;
    n.readcount();
    n.starttimer();
    banner.starttimer();   
    PushService.Listeners(navKey: navKey, onForegroundMessage: (){n.readcount(); banner.load(); });
  }
  
  @override
  Widget build(BuildContext context) {
    List pages=[HomeScreen(fun: () { setState(() {currentindex=1; index=2;}); },),AccesspermissionsScreen(index: index,), MedicalCheckupsScreen(submissionId: widget.submissionId,isnotification: widget.isnotification,),GuardianSignup()];
    return Scaffold(
      backgroundColor: Color(0xffF8FAFC),
      body: pages[currentindex],
     bottomNavigationBar:  DecoratedBox(
  
       decoration: BoxDecoration(
        color: const Color(0xffffffff),
        borderRadius: const BorderRadius.only(topLeft: Radius.circular(20),topRight: Radius.circular(20)),
        boxShadow: [
        BoxShadow(
          color: const Color(0xff000000).withOpacity(0.05),
            blurRadius:15,
          
            ),
        
       ]),
       child: ClipRRect(
        borderRadius: const BorderRadius.only(topLeft: Radius.circular(20),topRight: Radius.circular(20)),
         child: Padding(

           padding: const EdgeInsets.symmetric(vertical: 12),
           child: Theme(
             data: Theme.of(context).copyWith(
              splashColor: Colors.transparent,
              highlightColor: Colors.transparent
             ),
             child: BottomNavigationBar(
              
                type: BottomNavigationBarType.fixed,
                currentIndex: currentindex,
                elevation: 0,
                backgroundColor: const Color(0xffffffff),
                selectedItemColor: const Color(0xff2B6CB0),
                unselectedItemColor: const Color(0xff94A3B8),
                selectedFontSize: 12,
                unselectedFontSize: 12,
                selectedLabelStyle: const TextStyle(color:Color(0xff2B6CB0) ,fontWeight: FontWeight.w600),
                unselectedLabelStyle:const TextStyle(color:Color(0xff94A3B8) ,fontWeight: FontWeight.w600) ,
                iconSize: 24,
                
                
                onTap: (i){
                  setState(() {
                   currentindex=i; index=0;
                  });
                },
                items: [
                  BottomNavigationBarItem(
                    icon: Padding(
                      padding: const EdgeInsets.only(bottom: 8),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/fluent_home-32-regular.svg'),
                    ),
                    activeIcon: Padding(
                      padding: const EdgeInsets.only( bottom: 8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/fluent_home-32-filled.svg',),
                    )
                  ,label: "الرئيسية"),
                              BottomNavigationBarItem(
                    icon: Padding(
                      padding: const EdgeInsets.only(bottom:  8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/basil_lock-time-outline.svg'),
                    ),
                    activeIcon: Padding(
                      padding: const EdgeInsets.only(bottom:  8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/basil_lock-time-solid.svg',),
                    )
                  ,label: "الأذونات"),
             
                  BottomNavigationBarItem(
                    icon: Padding(
                      padding: const EdgeInsets.only(bottom:  8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/clarity_flask-line.svg'),
                    ),
                    activeIcon: Padding(
                      padding: const EdgeInsets.only(bottom:  8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/clarity_flask-solid.svg',),
                    )
                  ,label: "الفحوصات"),
             
                  BottomNavigationBarItem(
                    icon: Padding(
                      padding: const EdgeInsets.only(bottom: 8,),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/ep_user.svg'),
                    ),
                    activeIcon: Padding(
                      padding: const EdgeInsets.only(bottom:  8.0),
                      child: SvgPicture.asset('assets/images/icons/navigationbar/ep_user.svg',colorFilter: const ColorFilter.mode(Color(0xff2B6CB0), BlendMode.srcIn),),
                    )
                  ,label: "حسابي"),
             
                ]),
           ),
         ),
       ),
     ),
    
    );
  }
}