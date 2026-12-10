import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionmodel.dart';

abstract class Verticationstates {}
class Verticationinial extends Verticationstates{}
class Verticationloading extends Verticationstates{}

class VerticationLoded extends Verticationstates {
  final  Incomingeximanitionmodel item;
  final Files file;
  
  VerticationLoded({required this.file, required this.item});
}
enum VertError {notfound, unauthorized, noInternet, server, unknown,policy }
class VerticationError extends Verticationstates {
  
  final VertError type;
  VerticationError({required this.type});
}
enum ActionVertication{
  success,//200
  conflict,//409 يعني الطلب اصلا ما ينفعش معاه العمليه دي
  notfound,//404
  Expired,//410
  wrongpolicy,//403
  unauthorized,//401
  noInternet,//null
  server,//else
  unknown//not dioexeption
  }