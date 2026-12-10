
class Functionstimedate {
 static String datetostring(DateTime time){
  const List months=['يناير',
    'فبراير',
    'مارس',
    'أبريل',
    'مايو',
    'يونيو',
    'يوليو',
    'أغسطس',
    'سبتمبر',
    'أكتوبر',
    'نوفمبر',
    'ديسمبر'];
    final month=months[time.month-1];
    final hour=(time.hour%12==0?12:time.hour%12).toString().padLeft(2,'0');
    final minute=(time.minute).toString().padLeft(2,'0');
    final period=time.hour>12?'م':'ص';
    return '${time.day} $month ${time.year} . $hour:$minute $period';
     }
    static  String remaningtext(Duration t){
    if(t.isNegative ||t.inSeconds<=0){return 'انتهت المهلة';}
    else if(t.inHours==1){return'سينتهي بعد ساعة';}
    else if(t.inHours==2){ return'سينتهي بعد ساعتين ';}
    else if(t.inHours>2&& t.inHours<11){return 'سينتهي بعد ${t.inHours} ساعات';}
    else if(t.inHours>10){return 'سينتهي بعد ${t.inHours} ساعة';}
    else if(t.inMinutes <1){return 'سينتهي بعد أقل من دقيقة';}
    else if(t.inMinutes==1){ return'سينتهي بعد دقيقة';}
    else if(t.inMinutes==2){ return'سينتهي بعد دقيقتين ';}
    else if(t.inMinutes<11 &&t.inMinutes>1){return 'سينتهي بعد ${t.inMinutes} دقائق';}
    return'سينتهي بعد ${t.inMinutes} دقيقة';
  }
  static String dateslassh(DateTime date){
  return '${date.day}/${date.month}/${date.year}';
}
}

 