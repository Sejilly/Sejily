import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';

class Notificationcard extends StatelessWidget {
  final String type,title,body;
  final DateTime time;
  final bool isread;
  final VoidCallback? ontap;

   const Notificationcard({super.key,required this.isread,  this.ontap, required this.type, required this.title, required this.body, required this.time});
 
  String _plural( int n,String oneormany ,String two ,String few)=> n==1?oneormany:n==2?two:n<11?'$n $few':'$n $oneormany';
  String minutes(int n) =>_plural(n, 'دقيقة', 'دقيقتين', 'دقائق');
  String days(int n) =>_plural(n, 'يوم', 'يومين', 'أيام');
  String hours(int n) =>_plural(n, 'ساعة', 'ساعتين', 'ساعات');
  String months(int n) =>_plural(n, 'شهر', 'شهرين', 'أشهر');
  String years(int n)=>_plural(n, 'سنة', 'سنتين', 'سنين',);
  String join(String big,int small,String Function(int)fun)=> small==0?big:'$big و${fun(small)}';
  String _timeAgo(DateTime time){
    final d=DateTime.now().difference(time);
    if(d.inSeconds<60||d.isNegative)return 'الآن';
    if(d.inMinutes<60)return 'منذ ${minutes(d.inMinutes)}';
    if(d.inHours<24)return 'منذ ${join(hours(d.inHours), d.inMinutes%60, minutes)}';
    if(d.inDays<30)return 'منذ ${join(days(d.inDays), d.inHours%24, hours)}';
    if(d.inDays<365)return 'منذ ${join(months(d.inDays~/30), d.inDays%30, days)}';
    return 'منذ ${join(years(d.inDays~/365), (d.inDays%365)~/30, months)}';
  }
  
  @override
  Widget build(BuildContext context) {
     String filename=(type=='AccessRequested'||type=='RequestAccepted')?'access':type=='ExamFilesReceived'?'report':(type=='EmergencyAccess')?'light':'hugeicons_system_update';

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 20),
      child: GestureDetector(
         behavior: HitTestBehavior.opaque,
        onTap: ontap,
        child: Row(
         
          crossAxisAlignment: CrossAxisAlignment.center,
          children: [
          isread?const SizedBox(width: 8, height: 8,):
           SvgPicture.asset('assets/images/icons/notifications/notificationcard/Ellipse 1.svg'),
           const SizedBox(width: 8,),
           SvgPicture.asset('assets/images/icons/notifications/notificationcard/$filename.svg'),
           const SizedBox(width: 12,),
          Expanded(
            child:   Column(
              crossAxisAlignment: CrossAxisAlignment.start,
               children: [
                 Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                   children: [
                     Expanded(child: Text.rich( TextSpan(text: title ,style:const TextStyle(color: Color(0xff0B192C) ) ,))),
                     Text.rich(TextSpan(text:  _timeAgo(time) ,style:const TextStyle(color: Color(0xff475569) ) ))
                   ],
                 ),
                   Text.rich(TextSpan(text: body ,style:const TextStyle(color: Color(0xff475569),fontSize: 12 )))
               ],
            
             ),
          ),
         
          ],
        ),
      ),
    );
  }
}