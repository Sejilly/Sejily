

import 'package:mobile/medical_checkups/cubitstates/mytest/mytestmodel.dart';

abstract class Mytestsstates {}
class Mytestsinial extends Mytestsstates{}
class Mytestsloading extends Mytestsstates{}

class MytestsLoded extends Mytestsstates {
  final  List<Mytestmodel> item;  
  MytestsLoded({ required this.item});
}
enum mytestError { unauthorized, noInternet, server, unknown,policy,invalid }
class MytestsError extends Mytestsstates {
  final mytestError type;
  MytestsError({required this.type});
}
