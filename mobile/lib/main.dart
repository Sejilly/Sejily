import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/cubit.dart';
import 'package:mobile/auth/cubitstates.dart/cubite.dart';
import 'package:mobile/auth/model/icd11servece.dart';
import 'package:mobile/homepag/cubitstate/banner/cubit.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitioncubit.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestcubit.dart';
import 'package:mobile/notification/cubitstates/cubit.dart';
import 'package:mobile/splash.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter_localizations/flutter_localizations.dart';
final navKey = GlobalKey<NavigatorState>();
Future<void> main() async {
  
  WidgetsFlutterBinding.ensureInitialized();
  if(!kIsWeb)
   {await Firebase.initializeApp();}
await Icd11servece.loaddata();
 
 


runApp(const MyApp());
}

class MyApp extends StatelessWidget {
const MyApp({super.key});

@override
Widget build(BuildContext context) {
  return MultiBlocProvider(
  
    providers: [
       BlocProvider(create: (_)=>Cubiteauth(),),
       BlocProvider(create: (_)=>Notificationcubit(),),
       BlocProvider(create: (_)=>Accesspermissionscubit(),),
       BlocProvider(create: (_)=>Bannercubit(),),
       BlocProvider(create: (_)=>OneAccessRequestCubit(),),
       BlocProvider(create: (_)=>Emergencycubit(),),
       BlocProvider(create: (_)=>Incomingeximanitioncubit(),),
       BlocProvider(create: (_)=>Mytestscubit(),),
       
       ], 
    child:   MaterialApp(
    navigatorKey: navKey,
    debugShowCheckedModeBanner: false,
    title: 'Sejily',
    theme: ThemeData(
      fontFamily: 'Vazirmatin',
      useMaterial3: true,
      scaffoldBackgroundColor: const Color(0xffF8FAFC) 
    ),
    locale: const Locale('ar', 'EG'), // أو Locale('ar')

    supportedLocales: const [

    Locale('ar', 'EG'), // العربية

    Locale('en', 'US'), // الإنجليزية

    ],

    localizationsDelegates: const [

    GlobalMaterialLocalizations.delegate,

    GlobalWidgetsLocalizations.delegate,

    GlobalCupertinoLocalizations.delegate,

    ], 


    builder: (context, child) {
      return Directionality(
      textDirection: TextDirection.rtl,
       child: child!,
    );
    },
    
    home:  const Splash())
  );
}
}