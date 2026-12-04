import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/state.dart';
import 'package:mobile/accesspermissions/cubitstates/modelnormalrequist.dart';
import 'package:mobile/server.dart';
 
class OneAccessRequestCubit extends Cubit<OneAccessRequestsState>{
  OneAccessRequestCubit():super(OneAccesspermissionsinial());
  bool isloding=false;
  bool _action=false;
  int? _currentrequist;
   Actionaccess _error(Object e){
    if(e is DioException){
      var code=e.response?.statusCode;
      final data= e.response?.data;
      debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
       if(code==400){
        if((data is Map)&&data['title']=='Confirmation required' ) {
          return Actionaccess.confirmationrequierd;//rejected and close access if confirm false
        } else {
          return Actionaccess.baddata; //400 accept extended
        }
      }
      
      else if(code==409){return Actionaccess.conflict;}//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي
      else if(code==410){return Actionaccess.expired;}//410
     else if(code==404){return Actionaccess.notfound;}//404
     else if(code==403){return Actionaccess.wrongpolicy;}//403
     else if(code==401){return Actionaccess.unauthorized;}//401
     else if(code==null){return Actionaccess.noInternet;}//null
     else{return Actionaccess.server;}
  
  
  
  
 
    }else {return Actionaccess.unknown;}
   }
  Future< void> oneAccessRequest( {required  int accessRequestId})async{
    if(isloding)return;
    isloding=true;
   if(_currentrequist!=accessRequestId|| state is!OneAccessRequestLoded) emit(OneAccesspermissionsloading());
   _currentrequist=accessRequestId;
    try{
      var response=await server.get('/api/access-requests/patient/${accessRequestId}');
      final data=Map<String,dynamic>.from(response.data);
      

    emit(OneAccessRequestLoded(item: Accesspermissionitem.fromjson(data)));
     
    }catch(e){
    
    
    var type=AccessError.unknown;
    if(e is DioException){
        var code=e.response?.statusCode;
        debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
        if(code==401) {
          type= AccessError.unauthorized;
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
      if(state is!OneAccessRequestLoded ||type==AccessError.unauthorized){
        emit(OneAccessRequestsError(type: type));
      }
  
    }finally{
      isloding=false;
    }
  }
  Future <Actionaccess> acceptrequist({required int accessRequestId,required String durationType, DateTime? customEndDate})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    await server.post('/api/access-requests/patient/${accessRequestId}/accept',
    data:{
  "durationType": durationType,
  if(durationType=='Custom'&&customEndDate!=null)
  "customEndDate": customEndDate.toIso8601String().substring(0,10)
});
await oneAccessRequest(accessRequestId: accessRequestId);
 return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
  }
  Future <Actionaccess> rejectrequist({required int accessRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    await server.post('/api/access-requests/patient/$accessRequestId/reject',
    data:{
    "confirmed": true
      });
    await oneAccessRequest(accessRequestId: accessRequestId);
    return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
  }
  Future <Actionaccess> closerequist({required int accessRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    await server.post('/api/access-requests/patient/$accessRequestId/close',
    data:{
    "confirmed": true
      } );
    await oneAccessRequest(accessRequestId: accessRequestId);
    return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
  }
   Future <Actionaccess> undorequist({required int accessRequestId})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    await server.post('/api/access-requests/patient/$accessRequestId/rejection/undo',);
    await oneAccessRequest(accessRequestId: accessRequestId);
    return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
  }
  Future <Actionaccess> extendrequist({required int accessRequestId,required DateTime newEndDate})async{
  if(_action)return Actionaccess.conflict;
  _action=true;
   try{
    await server.post('/api/access-requests/patient/$accessRequestId/extend',
    data: {
    "newEndDate": newEndDate.toIso8601String().substring(0,10)
     });
    await oneAccessRequest(accessRequestId: accessRequestId);
    return Actionaccess.success;
   
   }catch(e){
      return _error(e);
   }finally{_action=false;}
   
  }


}