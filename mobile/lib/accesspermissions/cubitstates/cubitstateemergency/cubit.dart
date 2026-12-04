import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/modelemergency.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/states.dart';
import 'package:mobile/server.dart';

class Emergencycubit extends Cubit<EmergencyState>{
  Emergencycubit():super(Emergencyinial());
  bool isloding=false;
  int?_currentrequist;
    bool _action=false;
    Actionaccess _error(Object e){
    if(e is DioException){
      var code=e.response?.statusCode;
      debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
      
      
    if(code==409){return Actionaccess.conflict;}//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي//
      else if(code==429){return Actionaccess.tooManyRequests;}//429
     else if(code==404){return Actionaccess.notfound;}//404//
     else if(code==403){return Actionaccess.wrongpolicy;}//403//
     else if(code==401){return Actionaccess.unauthorized;}//401//
     else if(code==null){return Actionaccess.noInternet;}//null
     else{return Actionaccess.server;}
  
  
  
  
 
    }else {return Actionaccess.unknown;}
   }
  Future< void> emergencyoneAccessRequest( {required  int accessRequestId})async{
    if(isloding)return;
    isloding=true;
   if(_currentrequist!=accessRequestId|| state is!EmergencyLoded) emit(Emergencyloading());
   _currentrequist=accessRequestId;
    try{
      var response=await server.get('/api/emergency-reviews/${accessRequestId}');
      final data= Map<String,dynamic>.from(response.data);
      

    emit(EmergencyLoded(item: Modelemergency.fromjson(data)));
     
    }catch(e){
    
    
    var type=AccessError.unknown;
    if(e is DioException){
        var code=e.response?.statusCode;
        debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
        if(code==401) {
          type= AccessError.unauthorized;
        }
        else if(code==429){
          type=AccessError.tooManyRequests;
        }
        else if(code==404){
         type=AccessError.notfound;
        }else if(code==403){
          type=AccessError.policy;
        }else if(code==null){
          type=AccessError.noInternet;
        }else{
          type=AccessError.server;
        }
          
        
      }else{
        debugPrint('error $e');
        type= AccessError.unknown;
      }
      if(state is!EmergencyLoded ||type==AccessError.unauthorized){
        emit(EmergencysError(type: type));
      }
  
    }finally{
      isloding=false;
    }
  }
   Future <Actionaccess> confirmrequist({required int emergencyRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    final response= await server.post('/api/emergency-reviews/$emergencyRequestId/confirm',);
    final data=response.data;
     emit(EmergencyLoded(item: Modelemergency.fromjson( Map<String,dynamic>.from(data))));
   return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}

}
Future <Actionaccess> denyrequist({required int emergencyRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    final response= await server.post('/api/emergency-reviews/$emergencyRequestId/deny');
    final data=response.data;
     emit(EmergencyLoded(item: Modelemergency.fromjson( Map<String,dynamic>.from(data))));
   return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
}
Future <Actionaccess> undodenyrequist({required int emergencyRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    final response= await server.post('/api/emergency-reviews/$emergencyRequestId/deny/undo');
    final data=response.data;
     emit(EmergencyLoded(item: Modelemergency.fromjson( Map<String,dynamic>.from(data))));
   return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
}


}