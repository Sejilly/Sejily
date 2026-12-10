import 'package:dio/dio.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestmodel.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestsstates.dart';



import 'package:mobile/server.dart';

class Mytestscubit extends Cubit<Mytestsstates>{
  Mytestscubit():super(Mytestsinial());

  Future<void> load({String search='',required String type})async{
   
   emit(Mytestsloading());
    try{
      final response=await server.get('/api/exam-files/patient/records',queryParameters: 
      {if(search.isNotEmpty) 'search':search,
       'type':type});
      final data=List.from(response.data);
     
      emit(MytestsLoded( item: List.from(data).map((e)=>Mytestmodel.fromjson(Map<String,dynamic>.from(e))).toList()));

    }catch(e){
      mytestError errortype;
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        errortype=mytestError.noInternet;
        case 0:
        errortype=mytestError.unknown;
        case 400:
        errortype=mytestError.invalid;
        case 403:
        errortype=mytestError.policy;
        case 401:
        errortype=mytestError.unauthorized;
        default:
        errortype=mytestError.server;
       }
       emit(MytestsError(type: errortype));
    }
   
  }
}