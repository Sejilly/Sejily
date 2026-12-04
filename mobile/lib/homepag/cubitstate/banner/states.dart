
abstract class Bannerstates{}
class Bannerintit extends Bannerstates{}
class Bannerloading extends Bannerstates{}
class Bannerempty extends Bannerstates{}
class Bannersuccess extends Bannerstates{
  final int count,requestId;
  final String doctorName,workplaceName;
  final int? subjectPatientId;
  final Duration remainingTime;
  final String?subjectName;
  Bannersuccess({required this.count, required this.requestId, required this.remainingTime, required this.doctorName, required this.workplaceName, this.subjectPatientId, this.subjectName,});
}
class Bannererror extends Bannerstates {  
  final bool unauthorized;
  Bannererror({this.unauthorized = false});
}  

