abstract class NotificationsState {}
class NotificationsInitial extends NotificationsState {}
class NotificationsLoading extends NotificationsState {}
class Notificationsisempty extends NotificationsState {}
class NotificationsLoaded extends NotificationsState {}     
class NotificationsError extends NotificationsState {
  final bool unauthorized;
  NotificationsError({this.unauthorized = false});
}