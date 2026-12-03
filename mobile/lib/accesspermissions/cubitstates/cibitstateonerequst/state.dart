import 'package:mobile/accesspermissions/cubitstates/modelnormalrequist.dart';

abstract class OneAccessRequestsState{}
class OneAccesspermissionsinial extends OneAccessRequestsState{}
class OneAccesspermissionsloading extends OneAccessRequestsState{}

class OneAccessRequestLoded extends OneAccessRequestsState {
  Accesspermissionitem item;
  OneAccessRequestLoded({required this.item});
}
enum AccessError { unauthorized, noInternet, server, unknown,notfound,policy }
class OneAccessRequestsError extends OneAccessRequestsState {
  
  final AccessError type; // 401؟
  OneAccessRequestsError({required this.type});
}

enum Actionaccess{
  success,//200
  baddata,//400 accept extended
  confirmationrequierd, //rejected and close access if confirm false
  conflict,//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي
  expired,//410
  notfound,//404
  wrongpolicy,//403
  unauthorized,//401
  noInternet,//null
  server,//else
  unknown//not dioexeption
  }