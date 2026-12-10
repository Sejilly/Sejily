class Mytestmodel {
final  int fileId,submissionId;
final  String centerName,type,examName;
final DateTime procedureDate,addedToRecordAt;
Mytestmodel( {required this.fileId, required this.submissionId, required this.centerName, required this.type, required this.examName, required this.procedureDate, required this.addedToRecordAt,});
factory Mytestmodel.fromjson(Map<String,dynamic> item)=>
Mytestmodel(
fileId: item['fileId'],
submissionId: item['submissionId'],
centerName: item['centerName'],
type: item['type'], 
examName: item['examName'], 
procedureDate:DateTime.parse(item['procedureDate']).toLocal() ,
addedToRecordAt: DateTime.parse(item['addedToRecordAt']).toLocal());
}