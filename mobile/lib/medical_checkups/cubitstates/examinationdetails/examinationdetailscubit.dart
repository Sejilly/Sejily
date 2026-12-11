import 'package:dio/dio.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/medical_checkups/cubitstates/examinationdetails/examinationdetailsmodel.dart';
import 'package:mobile/medical_checkups/cubitstates/examinationdetails/examinationdetailsstates.dart';
import 'package:mobile/server.dart';

class Examinationdetailscubit extends Cubit<Examinationdetailsstates>{
  Examinationdetailscubit():super(Examinationdetailsinial());
  Future<void> load({required int fileId})async{
   
   emit(Examinationdetailsloading());
    try{
      final response=await server.get('/api/exam-files/patient/files/$fileId',);
      
     final data= Examinationdetailsmodel.fromjson(Map<String,dynamic>.from(response.data));
     
     
      emit(ExaminationdetailsLoded ( item: data));

    }catch(e){
      examnationError errortype;
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        errortype=examnationError.noInternet;
        case 0:
        errortype=examnationError.unknown;
        case 403:
        errortype=examnationError.policy;
        case 401:
        errortype=examnationError.unauthorized;
        case 404:
        errortype=examnationError.notfound;
        default:
        errortype=examnationError.server;
       }
       emit(ExaminationdetailsError(type: errortype));
    }
  }
}