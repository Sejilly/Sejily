import 'dart:async';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/pages/Emergencyrequistdetails.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/auth/cubitstates.dart/cubite.dart';
import 'package:mobile/navigationbar.dart';
import 'package:mobile/server.dart';

class PushService {
  static bool _listeners=false;
  static StreamSubscription ? _onmassege;
   static StreamSubscription ? _onopenmassege;
  static Widget? page(int? requestId,String? type,int? submissionId){
    if(((requestId==null&&submissionId==null ) ||type==null|| type.isEmpty)){return null;}

    switch(type){
      case 'ExamFilesReceived':
      return Navigationbar(isnotification: true,submissionId:submissionId ,currentindex: 2,);
      case'EmergencyAccess':
      if(requestId==null)return null;
      return Emergencyrequistdetails(accessRequestId: requestId,);
      case 'AccessRequested':
      case 'AccessExpired':
      case 'AccessClosed':
      case 'AccessExtended':
      case 'RequestAccepted':
      case 'RequestExpired':
      if(requestId==null)return null;
      return AccessrequestdetailsScreen(accessRequestId: requestId,);
      default:
      return null;}} 

  static Future< void> _open(GlobalKey<NavigatorState>navKey,Map<String, dynamic> data)async{
    
    if(navKey.currentState==null){return;}
    final requestId=int.tryParse(data['requestId']?.toString()??'');
    final type=data['type']?.toString();
    final submissionId=int.tryParse(data['submissionId']?.toString()??'');
    final pages=page(requestId, type,submissionId);
    if(pages==null)return;
    
    final cxt=  navKey.currentContext;
    final subjectPatientId=int.tryParse(data['subjectPatientId']?.toString()??'');
    if(cxt==null||! cxt.mounted) return;
    final auth=cxt.read<Cubiteauth>();
    final ok=await auth.ensureAccount(subjectPatientId);
    
   if(!cxt.mounted||!ok)return;
  final r=PageRouteBuilder(
                transitionDuration: const Duration(milliseconds: 300),
                reverseTransitionDuration: const Duration(milliseconds: 300),
                transitionsBuilder: (context, animation, secondaryAnimation, child) {
                  return FadeTransition(
                    opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                    child: child,);
                    
                },
                pageBuilder:(_, __, ___)=>pages);
  if(type=='ExamFilesReceived')
  { navKey.currentState!.pushAndRemoveUntil(r,(route)=>false);}
  else{navKey.currentState!.push(r);}
  
  }
  static  FirebaseMessaging get _fm=>FirebaseMessaging.instance;
  static Future<void>  registrationdivice()async{
    if(kIsWeb)return;
    await _fm.requestPermission();
    final token=await _fm.getToken();
    if(token==null)return;
     await _sendtoken(token);
  }
  static Future<void> _sendtoken(String token)async{
    if(kIsWeb)return;
    try{
     await server.post('/api/devices',data: {'token':token,'platform':'android'});
      debugPrint('PUSH: device registered');
      
    }catch(e){ debugPrint('PUSH register error: $e');}
  }
  static Future<void> logoutdevice()async{
    if(kIsWeb)return;  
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
    if(kIsWeb)return;
    if(_listeners)return;
    _listeners=true;
    _onmassege= FirebaseMessaging.onMessage.listen((m){
          debugPrint('PUSH foreground: ${m.data}');
          onForegroundMessage();

    });
   _onopenmassege= FirebaseMessaging.onMessageOpenedApp.listen((m){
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
  static void stopListeners(){
    if(kIsWeb)return;
    _onmassege?.cancel();
    _onopenmassege?.cancel();
    _onmassege=null;
    _onopenmassege=null;
    _listeners=false;
  }
}