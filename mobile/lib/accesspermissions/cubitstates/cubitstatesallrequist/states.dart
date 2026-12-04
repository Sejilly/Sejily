import 'package:mobile/accesspermissions/cubitstates/modelnormalrequist.dart';

class AccessRequestsState {}
class Accesspermissionsinial extends AccessRequestsState{}
class Accesspermissionsloading extends AccessRequestsState{}
class AccessRequestsLoaded extends AccessRequestsState {
  final List<Accesspermissionitem> items;
  final String status;   // التاب الحالي: All, Active, ...
  final bool hasMore;    // في دفعة تانية؟
  AccessRequestsLoaded({
    required this.items,
    required this.status,
    required this.hasMore,
  });
}

enum AccessError { unauthorized, noInternet, server, unknown }
class AccessRequestsError extends AccessRequestsState {
  
  final AccessError type; // 401؟
  AccessRequestsError({required this.type});
}