
import 'package:mobile/medical_checkups/cubitstates/examinationdetails/examinationdetailsmodel.dart';

abstract class Examinationdetailsstates {}
class Examinationdetailsinial extends Examinationdetailsstates{}
class Examinationdetailsloading extends Examinationdetailsstates{}

class ExaminationdetailsLoded extends Examinationdetailsstates {
  final  Examinationdetailsmodel item;
  
  
  ExaminationdetailsLoded({ required this.item});
}
enum examnationError {notfound, unauthorized, noInternet, server, unknown,policy }
class ExaminationdetailsError extends Examinationdetailsstates {
  
  final examnationError type;
  ExaminationdetailsError({required this.type});
}
