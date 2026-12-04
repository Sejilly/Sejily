import 'package:flutter/material.dart';

class ApprovedValidityPeriodCard extends StatelessWidget {
  final String typeperiod,start;
  final String? end;
  const ApprovedValidityPeriodCard({super.key, required this.typeperiod, required this.start,  this.end});

  @override
  Widget build(BuildContext context) {
    return  Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
     children: [
      const Text('مدة صلاحية الوصول',style: TextStyle(color:Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600)),
      const  SizedBox(height: 16,),
      Container(
         padding: const EdgeInsets.all(12),
      decoration:BoxDecoration(
        color: const Color(0xffffffff),
        border: Border.all(color: const Color(0xffE2E8F0)),
        borderRadius: BorderRadius.circular(12)
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
       children: [
        Text(typeperiod,style: const TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600),),
        const SizedBox(height: 8,),
        Text(start,style: const TextStyle(color: Color(0xff475569),fontSize: 12),),
        if(end!=null)
        Padding(
          padding: const EdgeInsets.only(top:  8.0),
          child: Text(end!,style: const TextStyle(color: Color(0xff475569),fontSize: 12),),
        ),
       ],
      ),
      )
     ],
    );
  }
}