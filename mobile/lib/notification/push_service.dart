import 'package:dio/dio.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/material.dart';
import 'package:mobile/accesspermissions/pages/Emergencyrequistdetails.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/server.dart';

class PushService {
  static Widget? page(int? requestId,String? type){
    if((requestId==null ||type==null|| type.isEmpty)){return null;}

    switch(type){
      case'EmergencyAccess':
      return Emergencyrequistdetails(accessRequestId: requestId,);
      case 'AccessRequested':
      case 'AccessExpired':
      case 'AccessClosed':
      case 'AccessExtended':
      case 'RequestAccepted':
      case 'RequestExpired':
      return AccessrequestdetailsScreen(accessRequestId: requestId,);
      default:
      return null;}} 

  static void _open(GlobalKey<NavigatorState>navKey,Map<String, dynamic> data){
    if(navKey.currentState==null){return;}
    final requestId=int.tryParse(data['requestId']?.toString()??'');
    final type=data['type']?.toString();
    final pages=page(requestId, type);
    if(pages==null)return;
  {navKey.currentState!.push( PageRouteBuilder(
                transitionDuration: const Duration(milliseconds: 300),
                reverseTransitionDuration: const Duration(milliseconds: 300),
                transitionsBuilder: (context, animation, secondaryAnimation, child) {
                  return FadeTransition(
                    opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                    child: child,);
                    
                },
                pageBuilder:(_, __, ___)=>pages));
    }}
  static FirebaseMessaging _fm=FirebaseMessaging.instance;
  static Future<void>  registrationdivice()async{
    await _fm.requestPermission();
    final token=await _fm.getToken();
    if(token==null)return;
     await _sendtoken(token);
  }
  static Future<void> _sendtoken(String token)async{
    try{
     await server.post('/api/devices',data: {'token':token,'platform':'android'});
      debugPrint('PUSH: device registered');
      
    }catch(e){ debugPrint('PUSH register error: $e');}
  }
  static Future<void> logoutdevice()async{
    final token=await _fm.getToken();
    if(token==null)return;
    try{
     await server.delete('/api/devices/${Uri.encodeComponent(token)}');
     debugPrint('PUSH: device delet');
    }catch(e){
       debugPrint('PUSH error: $e');
    }
  }
  static Future<void> Listeners({required GlobalKey<NavigatorState> navKey,required void Function() onForegroundMessage})async{
    FirebaseMessaging.onMessage.listen((m){
          debugPrint('PUSH foreground: ${m.data}');
          onForegroundMessage();

    });
    FirebaseMessaging.onMessageOpenedApp.listen((m){
      debugPrint('PUSH opened (background): ${m.data}');
     _open(navKey, m.data);

    });
    final frist=await FirebaseMessaging.instance.getInitialMessage();
      if (frist != null) {
    debugPrint('PUSH opened (terminated): ${frist.data}');
    WidgetsBinding.instance.addPostFrameCallback((timeStamp) {
      _open(navKey, frist.data);
    },);
    
  }

  }
}