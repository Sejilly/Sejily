import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/modelemergency.dart';

abstract class EmergencyState{}
class Emergencyinial extends EmergencyState{}
class Emergencyloading extends EmergencyState{}

class EmergencyLoded extends EmergencyState {
  Modelemergency item;
  EmergencyLoded({required this.item});
}
enum AccessError { unauthorized, noInternet, server, unknown,notfound,policy,tooManyRequests }
class EmergencysError extends EmergencyState {
  
  final AccessError type; // 401؟
  EmergencysError({required this.type});
}

enum Actionaccess{
  success,//200
  conflict,//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي
  tooManyRequests,//429
  notfound,//404
  wrongpolicy,//403
  unauthorized,//401
  noInternet,//null
  server,//else
  unknown//not dioexeption
  }