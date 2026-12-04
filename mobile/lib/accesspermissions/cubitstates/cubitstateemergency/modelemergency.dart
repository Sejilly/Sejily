class Modelemergency {
  final String doctorName,doctorSpecialization,workplaceName,confirmationStatus;
  final DateTime declaredAt,responseDeadline;
  final int requestId;
  final bool canRespond,canUndo;
  final String?response;
  final DateTime? undoDeadline,serverTime;
  
  Modelemergency(
    {this.serverTime,this.undoDeadline,  required this.requestId,required this.doctorName, required this.doctorSpecialization, required this.workplaceName, required this.confirmationStatus, required this.declaredAt, required this.responseDeadline, required this.canRespond, required this.canUndo, this.response,});

    factory Modelemergency.fromjson(Map<String,dynamic> item)=>
    Modelemergency(
      requestId: item['requestId'],
      doctorName: item['doctorName'],
      doctorSpecialization: item['doctorSpecialization'],
      workplaceName: item['workplaceName'],
      confirmationStatus: item['confirmationStatus'],
      declaredAt: DateTime.parse(item['declaredAt'] as String).toLocal(),
      responseDeadline: DateTime.parse(item['responseDeadline'] as String).toLocal(),
      canRespond: item['canRespond']??false,
      canUndo: item['canUndo']??false,
      undoDeadline:item['undoDeadline']==null?null:DateTime.parse(item['undoDeadline'] as String).toLocal(),
      serverTime:item['serverTime']==null?null:DateTime.parse(item['serverTime'] as String).toLocal(),
      );
      
}