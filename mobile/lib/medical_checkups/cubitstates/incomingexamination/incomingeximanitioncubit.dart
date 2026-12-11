import 'package:dio/dio.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionmodel.dart';

import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionstates.dart';
import 'package:mobile/server.dart';

class Incomingeximanitioncubit extends Cubit<Incomingeximanitionstates>{
  Incomingeximanitioncubit():super(Incomingeximanitioninial());
 int pendingSubmissionCount=0;
  Future<void> load({String search='',required String type})async{
   
   emit(Incomingeximanitionloading());
    try{
      final response=await server.get('/api/exam-files/patient/incoming',queryParameters: 
      {if(search.isNotEmpty) 'search':search,
       'type':type});
      final data=Map<String,dynamic>.from(response.data);
      pendingSubmissionCount=data['pendingSubmissionCount'];
      emit(IncomingeximanitionLoded(pendingSubmissionCount:(data['pendingSubmissionCount'] as num?)?.toInt()??0  , item: List.from(data['items']).map((e)=>Incomingeximanitionmodel.fromjson(Map<String,dynamic>.from(e))).toList()));

    }catch(e){
      IncomingError errortype;
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        errortype=IncomingError.noInternet;
        case 0:
        errortype=IncomingError.unknown;
        case 400:
        errortype=IncomingError.invalid;
        case 403:
        errortype=IncomingError.policy;
        case 401:
        errortype=IncomingError.unauthorized;
        default:
        errortype=IncomingError.server;
       }
       emit(IncomingeximanitionError(type: errortype));
    }
   
  }
}