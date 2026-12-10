import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionmodel.dart';

abstract class Incomingeximanitionstates {}
class Incomingeximanitioninial extends Incomingeximanitionstates{}
class Incomingeximanitionloading extends Incomingeximanitionstates{}

class IncomingeximanitionLoded extends Incomingeximanitionstates {
  final  List<Incomingeximanitionmodel> item;
  final int pendingSubmissionCount;
  IncomingeximanitionLoded({required this.pendingSubmissionCount, required this.item});
}
enum IncomingError { unauthorized, noInternet, server, unknown,policy,invalid }
class IncomingeximanitionError extends Incomingeximanitionstates {
  
  final IncomingError type;
  IncomingeximanitionError({required this.type});
}
