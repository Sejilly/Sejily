

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/examstates.dart';
import 'package:mobile/server.dart';

class Examcubit extends Cubit<Examstates>{
  Examcubit():super(Examinial());
  Future<void> load({required int fileId,bool issilent=false})async{
   final previous=state;
   if(!issilent) emit(Examloading());
    try{
      final response=await server.get('/api/exams/$fileId',);
      
     final data= ExamDetails.fromjson(Map<String,dynamic>.from(response.data));
     
     
      emit(ExamLoded ( item: data));

    }catch(e){
      if(issilent&&previous is ExamLoded){
        emit(ExamLoded(item:previous.item ));
        return;
      }

      Examerror errortype;
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        errortype=Examerror.noInternet;
        case 0:
        errortype=Examerror.unknown;
        case 403:
        errortype=Examerror.policy;
        case 401:
        errortype=Examerror.unauthorized;
        case 404:
        errortype=Examerror.notfound;
        default:
        errortype=Examerror.server;
       }
       emit(ExamError(type: errortype));
       
    }
  }
 
  Future<Explainerrorenum> explain({required int fileId})async{
    final current=state;
    if(current is! ExamLoded || current.explaining)return Explainerrorenum.error;
    emit(ExamLoded(item: current.item,explaining: true));
    try{
     await server.post('/api/exams/$fileId/explain');
     await load(fileId: fileId,issilent: true);
     return Explainerrorenum.success;
     
    }catch(e){
      emit(ExamLoded(item: current.item,explaining: false));
    if(e is DioException){
        var code=e.response?.statusCode;
        debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
        if(code==401) {
          return Explainerrorenum.unauthorized;
        }
        else if(code==503)
       { return Explainerrorenum.aiserverfailed;}
        else if(code==409)
       { return Explainerrorenum.conflict;}
        else if(code==429){
          return Explainerrorenum.reachedlimit;
        }
        else if(code==404){
         return Explainerrorenum.notfound;
        }else if(code==403){
          return Explainerrorenum.wrongpolicy;
        }else if(code==null){
          return Explainerrorenum.noInternet;
        }else{
          return Explainerrorenum.server;
        }
          
        
      }else{
        debugPrint('error $e');
        return Explainerrorenum.unknown;
      }
      

  }
}}