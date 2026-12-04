import 'package:flutter/material.dart';

class AccessrequestdetailsCard extends StatelessWidget {
  final String doctorname,specialty,workplace,accessType,requestDate;
  final  String? ExpirationDate;

  final bool isemergency;
  
   AccessrequestdetailsCard({super.key, required this.specialty, required this.workplace, required this.accessType, required this.requestDate, required this.doctorname,  this.isemergency=false, this.ExpirationDate});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(vertical: 16,horizontal: 14),
      decoration: BoxDecoration(
        color: const Color(0xffffffff),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xffE2E8F0))
      ),
      child:  Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(doctorname,style: TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),
          SizedBox(height: 16,),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('التخصص',style: TextStyle(color: Color(0xff475569)),),
              Expanded(child: Text( specialty ,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Container(decoration: BoxDecoration(border: Border.all(width: 0.5,color: const Color(0xffE2E8F0).withOpacity(0.60))),),
              ),
               Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('جهة العمل',style: TextStyle(color: Color(0xff475569)),),
              Expanded(child: Text(workplace,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Container(decoration: BoxDecoration(border: Border.all(width: 0.5,color: Color(0xffE2E8F0).withOpacity(0.60))),),
              ),
               Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('طبيعة الوصول',style: TextStyle(color: Color(0xff475569)),),
              Expanded(child: Text(accessType,style: TextStyle(color: Color(isemergency?0xffB91C1C :0xff0B192C)),textAlign: TextAlign.end,))], ),
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Container(decoration: BoxDecoration(border: Border.all(width: 0.5,color: Color(0xffE2E8F0).withOpacity(0.60))),),
              ),
               Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text('تاريخ ${isemergency?'الوصول':'الطلب'}',style: TextStyle(color: Color(0xff475569)),),
              Expanded(child: Text(requestDate,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
             if(isemergency)
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 12),
                child: Container(decoration: BoxDecoration(border: Border.all(width: 0.5,color: Color(0xffE2E8F0).withOpacity(0.60))),),
              ),
              if(isemergency)
               Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text('تاريخ الانتهاء',style: TextStyle(color: Color(0xff475569)),),
              Expanded(child: Text(ExpirationDate!,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),


        ],
      ),
    );
  }
}