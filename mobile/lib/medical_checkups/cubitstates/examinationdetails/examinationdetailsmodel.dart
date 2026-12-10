class Examinationdetailsmodel {
  final int fileId,submissionId;
  final String centerName,type,examName,processingStatus;
  final DateTime procedureDate,addedToRecordAt;
  final int? linkedOrderId;
  final String? doctorName;
  Examinationdetailsmodel({required this.fileId, required this.submissionId, required this.centerName, required this.type, required this.examName, required this.processingStatus, required this.procedureDate, required this.addedToRecordAt, this.linkedOrderId, this.doctorName,});
  factory Examinationdetailsmodel.fromjson(Map<String,dynamic>item)=>
  Examinationdetailsmodel(
    fileId: item['fileId'], 
    submissionId: item['submissionId'], 
    centerName: item['centerName'], 
    type: item['type'], 
    examName: item['examName'], 
    processingStatus: item['processingStatus']??"", 
    procedureDate: DateTime.parse(item['procedureDate']).toLocal(), 
    addedToRecordAt: DateTime.parse(item['addedToRecordAt']).toLocal(), 
    doctorName: item['doctorName'],
    linkedOrderId: item['linkedOrderId']);
}