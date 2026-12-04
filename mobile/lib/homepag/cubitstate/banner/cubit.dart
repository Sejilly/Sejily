import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/homepag/cubitstate/banner/states.dart';
import 'package:mobile/server.dart';

class Bannercubit extends Cubit<Bannerstates>{
  Bannercubit():super(Bannerintit());
  bool isloding=false;
  Timer? _timer;
  Future<void> load()async{
    if(isloding)return;
    isloding=true;
    if (state is Bannerintit) emit(Bannerloading());
    try{
      var response=await server.get('/api/home/banner');
      var data=   Map<String,dynamic>.from(response.data);
      final item= data['item']==null?null:Map<String,dynamic>.from(data['item']);
      final count =data['count'] as int;
      if(count<=0||item==null){emit(Bannerempty()); return;}
      
      final expireddate=DateTime.parse(item['expiresAt'] as String).toLocal();
      final remainingTime=expireddate.difference(DateTime.now());
      emit(Bannersuccess(count: count,
      requestId: item['requestId'] as int,  
      doctorName: item['doctorName'], 
      workplaceName: item['workplaceName'],
      subjectPatientId: item['subjectPatientId'],
      subjectName: item['subjectName'],
      remainingTime: remainingTime ));
      debugPrint('BANNER raw: ${response.data}', wrapWidth: 1024);
    }catch(e){
       if(e is DioException){
        debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
        if(e.response?.statusCode==401) {
          emit(Bannererror(unauthorized: true));
        }
        else if(state is! Bannersuccess){
          emit(Bannererror());
        }
        
      }else{

        debugPrint('error $e');
        if(state is! Bannersuccess) {
          emit(Bannererror());
        }
      }
    }finally{isloding=false;}
  } 
   void starttimer(){
  _timer??=Timer.periodic(Duration(seconds: 45), (_)=>load());
 }
 void stoptimer(){
  _timer?.cancel();
  emit(Bannerintit());
  _timer=null;
 }
 @override
  Future<void> close() {
  stoptimer();
  return super.close();
}

}