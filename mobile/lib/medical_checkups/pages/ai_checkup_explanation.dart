import 'package:flutter/material.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/labResultCard.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/radiology_explanation.dart';

class AiCheckupExplanation extends StatefulWidget {
  
  final ExamDetails item;
  const AiCheckupExplanation({super.key,  required this.item});

  @override
  State<AiCheckupExplanation> createState() => _AiCheckupExplanationState();
}

class _AiCheckupExplanationState extends State<AiCheckupExplanation> {
  String? match (int observationId,ExamDetails item){
    if(item.explanation==null||item.explanation?.items==null||item.explanation!.items!.isEmpty)return null;
    int i=item.explanation!.items!.indexWhere((e)=>e.observationId==observationId);
    if(i==-1){return null;}
    else {return item.explanation!.items![i].text;}
  }
  @override
  Widget build(BuildContext context) {
    final item=widget.item;
    return  Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
          Text(item.explanation==null||!(item.explanation?.status=='Generated')?'نتائج الفحص': 'الشرح المبسط للنتائج',style: const TextStyle(color: Color(0xff0B192C),fontSize: 16),),
          if(item.explanation?.status=='Generated')
         const SizedBox(height: 8,),
          if(item.explanation?.status=='Generated')
          Text( item.explanation!.disclaimer??'شرح توضيحي مبسّط يعتمد على بيانات التقرير، ولا يُغني عن استشارة الطبيب.',style: const TextStyle(color: Color(0xff475569)),),
         const SizedBox(height: 20,),
         if(!item.processing.isProcessing)
         if(item.examType=='Laboratory'&&item.labResults!=null&&item.labResults!.isNotEmpty)
         ...List.generate(item.labResults!.length, (i){
          return Column(
           children: [
            Labresultcard(item:item.labResults![i],explain:match(item.labResults![i].observationId, item) ,),
            if(i!=item.labResults!.length-1)
            const SizedBox(height: 16,)
           ],
          );
         })
         else if(item.examType=='Radiology')
          RadiologyExplanation(item:item)

      ],

    );
  }
}