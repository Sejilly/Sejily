import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/cubitstates/modelnormalrequist.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/states.dart';
import 'package:mobile/server.dart';

class Accesspermissionscubit extends Cubit<AccessRequestsState>{
  Accesspermissionscubit():super(Accesspermissionsinial());
  List<Accesspermissionitem> Accesspermissions=[];
  bool isloding=false;
  String _status='All';
   String?nextcursor;
  
 
  List<Accesspermissionitem> _parse(dynamic list)=>
   (List.from(list['requests'])  ).map((e)=>Accesspermissionitem.fromjson( Map<String,dynamic>.from(e))).toList();
  
   void _error(var e){
    if(e is DioException){
        debugPrint('error ${e.response?.statusCode} data ${e.response?.data}');
        if(e.response?.statusCode==401) {
          emit(AccessRequestsError(type: AccessError.unauthorized));
        }
        else if(e.response?.statusCode==null){
          emit(AccessRequestsError(type: AccessError.noInternet));
        }else{
          emit(AccessRequestsError(type: AccessError.server));
        }
          
        
      }else{
        debugPrint('error $e');
        emit(AccessRequestsError(type: AccessError.unknown));
      }
   }
  /*تحميل اول مره*/
  Future load(String status,{bool silent=false})async{
    
    isloding=true;
    nextcursor=null;
    _status =status;    
    if(!silent) emit(Accesspermissionsloading());
    try{
     var response=await server.get('/api/patient-access/my-requests',queryParameters: {'limit':10,'status':status});
     debugPrint('RES ${response.requestOptions.path}: ${response.data}', wrapWidth: 1024);
     if (_status != status) return;
     var data=  Map<String,dynamic>.from(response.data);
     nextcursor=data['nextCursor'];
     emit(AccessRequestsLoaded(items: _parse(data),status: status, hasMore: data['hasMore'],));
     
    }
    catch(e){
      if(_status==status){
        if(silent)debugPrint('refresh error $e'); 
        else{ _error(e);}
      }
    
    }finally{
     if (_status == status) isloding = false;
    }
  }
  /*تحميل زياده مره تانيه */
  Future<void> loadmore()async{
    final current=state;
    
    if(current is! AccessRequestsLoaded||isloding)return;
    if(!current.hasMore||nextcursor==null)return;
    isloding=true;
    final myStatus = _status;
    try{
     var response=await server.get('/api/patient-access/my-requests',queryParameters: {'limit':10,'cursor':nextcursor,'status': _status});
     if(myStatus!=_status)return;
     var data= Map<String,dynamic>.from(response.data);
     nextcursor=data['nextCursor'];
      var ids=current.items.map((e)=>e.requestId).toSet();
     var fetch=_parse(response.data).where((n)=>!ids.contains(n.requestId));
     emit(AccessRequestsLoaded(items: [...current.items,...fetch], status: _status, hasMore: data['hasMore'],));
    }
    catch(e){
      debugPrint('loadmore error $e'); 
    }finally{
      if (_status == myStatus) isloding=false;
    }
  }

}