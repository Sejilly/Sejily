import 'package:flutter/material.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/medical_checkups/widgets/typeexmanation.dart';

class ExmanationdetailsCard extends StatelessWidget {
  
  final String centerName,examinationname,type;
  final DateTime examinationdate;
  final  String? doctorname;
  final int? linkedOrderId;

  
  
   const ExmanationdetailsCard({super.key, required this.centerName, required this.examinationname,  this.doctorname,  required this.examinationdate, required this.type,  this.linkedOrderId});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(vertical: 16,),
      decoration: BoxDecoration(
        color: const Color(0xffffffff),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xffE2E8F0))
      ),
      child:  Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
         Padding(
           padding:  const EdgeInsets.symmetric(horizontal: 14),
           child:  Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                 const Text('بيانات الفحص',style: TextStyle(color: Color(0xff0B192C),fontWeight:FontWeight.w600,fontSize: 16),),
                Typeexmanation(type: type,)            ], ),
         ),
              Divider(thickness: 0.5,color: Color(0xffE2E8F0),height: 32,),
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 14),
            child: Column(
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    const Text('اسم المركز',style: TextStyle(color: Color(0xff475569)),),
                    Expanded(child: Text( centerName ,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
                SizedBox(height: 16,),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    const Text('اسم الفحص',style: TextStyle(color: Color(0xff475569)),),
                    Expanded(child: Text(examinationname,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
                SizedBox(height: 16,),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    const Text('تاريخ إجراء الفحص',style: TextStyle(color: Color(0xff475569)),),
                    Expanded(child: Text(Functionstimedate.dateslassh(examinationdate),style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),
                if(doctorname!=null)
                const SizedBox(height: 16,),
                if(doctorname!=null)
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    const Text('الطلب الطبي المرتبط',style: TextStyle(color: Color(0xff475569)),),
                    Expanded(child: Text(doctorname!,style: const TextStyle(color: Color(0xff0B192C)),textAlign: TextAlign.end,))], ),


              ],
            ),
          ),
             
              
           


        ],
      ),
    );
  }
}