import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionmodel.dart';
import 'package:mobile/medical_checkups/cubitstates/verticationpage/verticationpagestates.dart';
import 'package:mobile/server.dart';

class Verticationpagecubit extends Cubit<Verticationstates>{
  Verticationpagecubit():super(Verticationinial());
   ActionVertication _error(Object e){
    if(e is DioException){
      debugPrint('error ... data ${e.response?.data}');
      var code=e.response?.statusCode;
      debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
      
      
    if(code==409){return ActionVertication.conflict;}//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي//
      else if(code==410){return ActionVertication.Expired;}//410
     else if(code==404){return ActionVertication.notfound;}//404//
     else if(code==403){return ActionVertication.wrongpolicy;}//403//
     else if(code==401){return ActionVertication.unauthorized;}//401//
     else if(code==null){return ActionVertication.noInternet;}//null
     else{return ActionVertication.server;}
  
  
  
  
 
    }else {return ActionVertication.unknown;}
   }
    Future<void> load({required int submissionId,required int fileId})async{
   
   emit(Verticationloading());
    try{
      final response=await server.get('/api/exam-files/patient/submissions/$submissionId',);
      
     final data= Incomingeximanitionmodel.fromjson(Map<String,dynamic>.from(response.data));
      final file=data.examinations.where((e)=>e.fileId==fileId).firstOrNull;
      if(file==null)
      {emit(VerticationError(type: VertError.notfound)); return;}
     
      emit(VerticationLoded ( item: data,file: file));

    }catch(e){
      VertError errortype;
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        errortype=VertError.noInternet;
        case 0:
        errortype=VertError.unknown;
        case 403:
        errortype=VertError.policy;
        case 401:
        errortype=VertError.unauthorized;
        case 404:
        errortype=VertError.notfound;
        default:
        errortype=VertError.server;
       }
       emit(VerticationError(type: errortype));
    }
   
  }
  Future<ActionVertication> accept({required int fileId})async{
    try{
     await server.post('/api/exam-files/patient/files/$fileId/accept');
      return ActionVertication.success;

    }catch(e){
      return _error(e);
    }
  }
   Future<ActionVertication> reject({required int fileId})async{
    try{
     await server.post('/api/exam-files/patient/files/$fileId/reject',data: {
  "confirmed": true
});
      return ActionVertication.success;
    }catch(e){
      
      return _error(e);
    }
  }
}