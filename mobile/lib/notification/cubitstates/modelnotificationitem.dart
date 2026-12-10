class Notificationitem{
  final int id;
  final String type, title, body;
  final bool isRead;
  final DateTime createdAt;
  final int? requestId;
  final int? subjectPatientId,submissionId,examFileId;
  Notificationitem({ this.submissionId, this.examFileId,required this.id,required this.type,required this.title,required this.body,required this.isRead,required this.createdAt, this.requestId, this.subjectPatientId});
  Notificationitem copyWith({bool? isRead})=>Notificationitem
  (id: id, type: type,examFileId: examFileId,submissionId: submissionId ,title: title, body: body, isRead: isRead??this.isRead, createdAt: createdAt,requestId: requestId,subjectPatientId: subjectPatientId);
  factory Notificationitem.fromjson(Map<String,dynamic> item)=>
  Notificationitem(
  id:item['id'],
  type: item['type'],
  title: item['title'],
   body: item['body'],
    isRead: item['isRead'], 
  createdAt:DateTime.parse(item['createdAt']).toLocal() ,
  requestId: item['requestId'] ,
  subjectPatientId: item['subjectPatientId'] ,
  examFileId: item['examFileId'],
  submissionId: item['submissionId']);
}