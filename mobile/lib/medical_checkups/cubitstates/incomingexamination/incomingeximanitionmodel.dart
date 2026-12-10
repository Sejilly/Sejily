class Incomingeximanitionmodel{
  final int submissionId;
  final String centerName,type;
  final DateTime sentAt,verificationDeadlineUtc;
  final bool verificationExpired;
  final List<Files> examinations;
  final String? doctorName;
  final int?linkedOrderId;
  Incomingeximanitionmodel({this.linkedOrderId,this.doctorName,required this.submissionId, required this.centerName, required this.type, required this.sentAt, required this.verificationDeadlineUtc, required this.verificationExpired, required this.examinations, });
  factory Incomingeximanitionmodel.fromjson(Map<String,dynamic> item)=>
  Incomingeximanitionmodel(
   doctorName: item['doctorName'],
   submissionId: item['submissionId'],
   centerName: item['centerName'],
   type: item['type'], 
   sentAt:  DateTime.parse(item['sentAt']).toLocal(), 
   verificationDeadlineUtc: DateTime.parse(item['verificationDeadlineUtc']).toLocal(),
   verificationExpired: item['verificationExpired'], 
   linkedOrderId: item['linkedOrderId'],
   examinations: (item['files'] as List).map((e)=>Files.fromjson( Map<String,dynamic>.from(e))).toList());

}
class Files{
  final int fileId;
  final String examName,status;
  final DateTime procedureDate;
  final bool canAccept,canReject;
  final String ?filename;
  Files({this.filename,required this.fileId, required this.examName, required this.status, required this.procedureDate, required this.canAccept, required this.canReject,});
  factory Files.fromjson(Map<String,dynamic> item)=>
  Files(fileId: item['fileId'], 
  examName: item['examName'],
  status: item['status'],
  procedureDate: DateTime.parse(item['procedureDate']).toLocal(),
  canAccept: item['canAccept'],
  canReject: item['canReject'],
  filename: item['filename']);
  
}