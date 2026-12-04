class Accesspermissionitem{
  final int requestId;
  final String doctorname,doctorspecialization,workplacename,accessType,status;
  final  DateTime sentAt;
  final String? validityType,statusLabel;
  final DateTime? accessStartedAt,accessExpiresAt,closedAt,rejectionUndoUntil,requestExpiresAt;
  final bool canAccept, canReject, canUndoRejection, canClose, canExtend,isEmergency;
  final String? statusReason;
  final bool isaccessemergency;
  Accesspermissionitem(  {this.isaccessemergency=false,required this.canAccept, required this.canReject, required this.canClose, required this.canExtend,this.statusLabel,this.isEmergency=false,this.canUndoRejection=false,this.rejectionUndoUntil,this.closedAt, this.requestExpiresAt, this.accessStartedAt, this.accessExpiresAt,this.validityType,required this.requestId,required this.doctorname,required this.doctorspecialization,required this.workplacename, required this.accessType, required this.status, required this.sentAt, this.statusReason,});
  factory Accesspermissionitem.fromjson(Map<String,dynamic>item)=>

  Accesspermissionitem(
    
    requestId: item['requestId'],
    doctorname: (item['doctor']['name']??item['doctor']['fullName']),
    doctorspecialization: item['doctor']['specialization'] ,
    workplacename: item['workplace']['name'] ,
    accessType: item['accessType'], 
    status: item['status'],
    sentAt:DateTime.parse(item['sentAt'] ).toLocal() ,
    requestExpiresAt:item['requestExpiresAt']==null?null:DateTime.tryParse(item['requestExpiresAt'] )?.toLocal(), 
    accessStartedAt:item['accessStartedAt']==null?null:DateTime.tryParse(item['accessStartedAt'] )?.toLocal(), 
    accessExpiresAt:item['accessExpiresAt']==null?null: DateTime.tryParse(item['accessExpiresAt'] )?.toLocal(), 
    closedAt:item['closedAt']==null?null: DateTime.tryParse(item['closedAt'] )?.toLocal(),
    rejectionUndoUntil:item['rejectionUndoUntil']==null?null: DateTime.tryParse(item['rejectionUndoUntil'])?.toLocal(),
    statusReason: item['statusReason'],
    validityType:item['validityType'] ,
    isEmergency: item['isEmergency']??(item['accessType'] == 'Emergency'),
    statusLabel: item['statusLabel'],
    canAccept: item['canAccept']??false,
    canReject: item['canReject']??false, 
    canClose: item['canClose']??false,
    canExtend: item['canExtend']??false,
    canUndoRejection: item['canUndoRejection']??false,
    isaccessemergency: item['emergencyConfirmation']?['status']=='WaitingForConfirmation'
    ); }
  
  