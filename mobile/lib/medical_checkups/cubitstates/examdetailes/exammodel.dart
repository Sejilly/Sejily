
class Processing{
  final String status;
  final String? message;
  Processing({ this.message,required this.status});
  factory Processing.fromjson(Map<String,dynamic> item)=>
  Processing(status:item['status'],message: item['message']);
  bool get isProcessing=>status=='Processing';
  bool get isSuccess=>status=='Success';
  bool get isFailed=>status=='Failed';
  bool get isLowConfidence=>status=='LowConfidence';
}
class LabResultitem{
 final int  observationId;
 final String name,value,flag;
 final String?unit,referenceRange;
 LabResultitem({required this.observationId, required this.name, required this.value,  this.unit,  this.referenceRange, required this.flag});
 factory LabResultitem.fromjson(Map<String,dynamic> item)=>
 LabResultitem(
  observationId: item['observationId'], 
  name: item['name'], 
  value: item['value'], 
  unit: item['unit'], 
  referenceRange: item['referenceRange'], 
  flag: item['flag']);
}
class Explanationiem{
  final int observationId;
  final String text;
  Explanationiem({required this.observationId, required this.text});
 factory Explanationiem.fromjson(Map<String,dynamic> item)=>Explanationiem(observationId: item['observationId'], text: item['text']);
}
class Explanation{
  final String status;
  final List<Explanationiem> ?items;
  final String? overallSummary,disclaimer;
  DateTime? generatedAt;
  
  Explanation({required this.status, required this.items ,this.overallSummary,this.disclaimer,this.generatedAt});
  factory Explanation.fromjson(Map<String,dynamic> item)=>
  Explanation(status: item['status'],
   items:item['items']==null? null: List.from(item['items']).map((e)=>Explanationiem.fromjson(Map<String,dynamic>.from(e))).toList(),
   overallSummary:item['overallSummary'],
   disclaimer: item['disclaimer'],
   generatedAt: item['generatedAt']==null?null:DateTime.parse(item['generatedAt']).toLocal()) ;

}
class ExplainButton {
  final String state;
  final String ? reasonCode,message;
  ExplainButton({required this.state, this.reasonCode, this.message});
  factory ExplainButton.fromjson(Map<String,dynamic> item)=>ExplainButton(state: item['state'],reasonCode: item['reasonCode'],message: item['message']);
  bool get isEnable=>state=='Enabled';
  bool get isGenerated=>state=='Generated';
  bool get isDisabled=>state=='Disabled';
}
class Radiology{
  final String bodyPart,impression;
  Radiology({required this.bodyPart, required this.impression});
  factory Radiology.fromjson(Map<String,dynamic> item)=>Radiology(bodyPart: item['bodyPart'],impression: item['impression']);
}
class ExamDetails{
  final int examFileId;
  final String centerName,examType,examName;
  final DateTime procedureDate,addedToRecordAt;
  final int? linkedOrderId;
  final String?linkedOrderDoctorName;
  final Processing  processing;
  final List<LabResultitem>? labResults;
  final Radiology? radiology;
  final Explanation? explanation;
  final ExplainButton explainButton;
   ExamDetails({required this.examFileId, required this.centerName, required this.examType, required this.examName, required this.procedureDate, required this.addedToRecordAt, this.linkedOrderId, required this.processing, this.labResults, this.radiology, this.explanation, required this.explainButton,this.linkedOrderDoctorName});
   factory ExamDetails.fromjson(Map<String,dynamic> item)=>
   ExamDetails(
    examFileId: item['examFileId'],
    centerName: item['centerName'],
    examType: item['examType'],
    examName: item['examName'], 
    procedureDate: DateTime.parse(item['procedureDate']).toLocal(), 
    addedToRecordAt: DateTime.parse(item['addedToRecordAt']).toLocal(), 
    processing:Processing.fromjson(Map<String,dynamic>.from(item['processing'])) , 
    explainButton: ExplainButton.fromjson(Map<String,dynamic>.from(item['explainButton'])),
    linkedOrderId: item['linkedOrderId'],
    linkedOrderDoctorName: item['linkedOrderDoctorName'],
    labResults:item['labResults']==null?null:List.from(item['labResults']).map((e)=>LabResultitem.fromjson(Map<String,dynamic>.from(e))).toList(),
    radiology:item['radiology']==null?null: Radiology.fromjson(Map<String,dynamic>.from(item['radiology'])),
    explanation:item['explanation']==null?null: Explanation.fromjson(Map<String,dynamic>.from(item['explanation']))
    );
}
