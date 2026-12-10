import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/notification/cubitstates/modelnotificationitem.dart';
import 'package:mobile/notification/cubitstates/states.dart';
import 'package:mobile/server.dart';

class Notificationcubit extends Cubit<NotificationsState>{
  Notificationcubit():super(NotificationsInitial());
  List<Notificationitem> notifications=[];
  bool isloding=false;
  int unreadcount=0;
  Timer? _timer;
  List<Notificationitem> _parse(dynamic list)=>
   (list as List).map((e)=>Notificationitem.fromjson( Map<String,dynamic>.from(e))).toList();
   String?nextcursor;
  void _error(Object e) {
  bool unauthorized = false;
  if (e is DioException) {
    debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
    unauthorized = e.response?.statusCode == 401;
  } else {
    debugPrint('error $e');
  }
  if (unauthorized || notifications.isEmpty) {
    emit(NotificationsError(unauthorized: unauthorized));
  }
}
  /*تحميل اول مره*/
  Future load()async{
    if(isloding)return;
    isloding=true;
    
   if (notifications.isEmpty) emit(NotificationsLoading());
    try{
     var response=await server.get('/api/notifications',queryParameters: {'limit':20});
     nextcursor=response.data['nextCursor'];
    
     notifications..clear()..addAll(_parse(response.data['items']??[]));

     emit(NotificationsLoaded());
    }
    catch(e){
     _error(e);
    }finally{
      isloding=false;
    }
  }
  /*تحميل زياده مره تانيه */
  Future<void> loadmore()async{
    
    if(nextcursor==null||isloding)return;
    isloding=true;
    
    try{
     var response=await server.get('/api/notifications',queryParameters: {'limit':20,'cursor':nextcursor});
      nextcursor=response.data['nextCursor'];
      var ids=notifications.map((e)=>e.id).toSet();
     notifications.addAll(_parse(response.data['items']).where((n)=>!ids.contains(n.id)));
     emit(NotificationsLoaded());
    }
    catch(e){
      _error(e);
    }finally{
      isloding=false;
    }
  }
  /*تعليم مقروء*/
 Future<void> markread({required Notificationitem item})async{
  if (item.isRead) return;
  final i=notifications.indexWhere((e)=>e.id==item.id);
  if(i==-1)return;
  notifications[i]=item.copyWith(isRead: true);
  if(unreadcount>0) {
    unreadcount--;
  }
   emit(NotificationsLoaded());
  try{
    await server.post('/api/notifications/${item.id}/read');
    await readcount();
     
  }catch(e){
    unreadcount++;
     final i=notifications.indexWhere((e)=>e.id==item.id);
    if(i!=-1) {
      notifications[i]=item.copyWith(isRead: false);
    }
     emit(NotificationsLoaded());

    _error(e);}
 }
/*قراءه العداد */
Future<void> readcount()async{
  try{
       final res = await server.get('/api/notifications/unread-count');
      final c = res.data['count']  ;
      if(c==unreadcount)return;
      final increase=c>unreadcount;
       unreadcount=c;
       debugPrint('UNREAD = $unreadcount');
       emit(NotificationsLoaded());
       if(increase && notifications.isNotEmpty){ load(); }
       
  }catch(e){
    debugPrint('UNREAD COUNT ERROR $e');
    if(e is DioException && e.response?.statusCode==401)stoptimer();
  }
}
/*تعليم الكل كمقروء */
 Future<void> markeAllread()async{
  
  try{
  
    var response= await server.post('/api/notifications/read-all');
    unreadcount=0;
   notifications= notifications.map((e)=>e.copyWith(isRead: true)).toList();
   emit(NotificationsLoaded());
  

  }catch(e){_error(e);}
 }
 Future remove(Notificationitem item)async{
  try{
    await server.delete('/api/notifications/${item.id}');
    notifications.removeWhere((e)=>e.id==item.id);
    await readcount();
    emit(NotificationsLoaded());
  }catch(e){_error(e);}
 }
 /*اول ما يسجل دخول يبدا تحديث لو في قراءه ولا لا  */
 void starttimer(){
  _timer??=Timer.periodic(Duration(seconds: 45), (_)=>readcount());
 }
 void stoptimer(){
  _timer?.cancel();
  _timer=null;
 }
 void reset(){
  stoptimer();
  unreadcount=0;
  notifications.clear();
  nextcursor=null;
  isloding =false;
  emit(NotificationsInitial());
 }
@override
Future<void> close() {
  stoptimer();
  return super.close();
}

}
