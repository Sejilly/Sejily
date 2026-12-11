

import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';

abstract class Examstates {}
class Examinial extends Examstates{}
class Examloading extends Examstates{}

class ExamLoded extends Examstates {
  final  ExamDetails item;
  final bool explaining;
  
  
  ExamLoded( { required this.item,this.explaining=false});
}
enum Examerror {notfound, unauthorized, noInternet, server, unknown,policy }
class ExamError extends Examstates {
  
  final Examerror type;
  ExamError({required this.type});
}
 enum  Explainerrorenum {
  error,
  success,//200//
  notfound,//404//
  conflict,//409 //
  aiserverfailed,//503//
  wrongpolicy,//403//
  unauthorized,//401//
  reachedlimit,//429//
  noInternet,//null//
  server,//else//
  unknown//not dioexeption
  }
