import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/cubit.dart';
import 'package:mobile/accesspermissions/pages/Emergencyrequistdetails.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/auth/cubitstates.dart/cubite.dart';
import 'package:mobile/auth/pages/Onboarding_Screen.dart';
import 'package:mobile/main.dart';
import 'package:mobile/navigationbar.dart';
import 'package:mobile/notification/push_service.dart';
import 'package:mobile/test.dart';


class Splash extends StatefulWidget {
  const Splash({super.key}); 

  @override
  State<Splash> createState() => _SplashState();
}

class _SplashState extends State<Splash> {
  @override
  void initState() {

    super.initState();
    Future.delayed(const Duration(seconds: 3),()async{
     if(!mounted)return;
     final token=await const FlutterSecureStorage().read(key: 'token');
     if(!mounted)return;
     if(token!=null){
      await context.read<Cubiteauth>().getsession();
     }
    
     Navigator.pushReplacement(context,MaterialPageRoute(builder: (context)=>token==null?const onboarding_Screen():const Navigationbar()));
   
    });
  }
  @override
  Widget build(BuildContext context) {

    return Scaffold(
      resizeToAvoidBottomInset: true,
      body: Container(
        width: double.infinity,
        height: double.infinity,
        decoration: const BoxDecoration(
          gradient: LinearGradient(
           begin : Alignment.topLeft,
           end : Alignment.bottomRight,
           colors: [Color(0xFFD9E5EF),Color(0xFFF8FAFC),Color(0xFFD9E5EF)])
        ),
        child: SizedBox.expand(
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.center,
            children: [
              Spacer(),
              Column(
                mainAxisAlignment: MainAxisAlignment.center,
                crossAxisAlignment: CrossAxisAlignment.center,
                mainAxisSize: MainAxisSize.min,
                children: [
                 SvgPicture.asset("assets/images/Sejilly_Logo.svg"),
                 Transform.translate
                 (offset:const Offset(0, -40),
                  child: const Text("سِجِلّي",style: TextStyle(fontWeight: FontWeight.w700, fontSize: 32,color:Color(0xFF0B192C) ),))
                ],
              ),
              const Spacer(),
              const Padding(
                padding: EdgeInsets.all(18),
                child: Text("جميع الحقوق محفوظة © ٢٠٢٧ سِجِلّي.",style: TextStyle(fontSize: 12,color: Color(0xff0B192C)),),
              )
              
            ],
          ),
        ),
      ),
    );
  }
}