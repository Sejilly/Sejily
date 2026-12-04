import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/widgets/textfeild.dart';
import 'package:mobile/auth/widgets/field/texttfild.dart';

class Determiningvalidityperiod extends StatefulWidget {
  final Function ontap;
  final int? selectionindex;
  final GlobalKey<FormState> globalKey;
   final  TextEditingController controller;
   final Function onChanged;
   final bool isSubmitted;
   final bool isregected;
   const Determiningvalidityperiod({super.key, required this.ontap, required this.selectionindex,required this.globalKey, required this.controller, required this.onChanged, required this.isSubmitted,required this.isregected});

  @override
  State<Determiningvalidityperiod> createState() => _DeterminingvalidityperiodState();
}

class _DeterminingvalidityperiodState extends State<Determiningvalidityperiod> {
   Map<String,String> accessOptions={
    'لمدة العلاج فقط':'يبقى مفتوحاً طوال مدة العلاج المكتوبة في آخر كشف.',
      "وصول دائم":'يبقى مفتوحاً حتى تغلقه أنت أو الطبيب.',
      'لمدة مخصصة':'ينتهي تلقائيا بعد المدة التي تحددها أنت.'
      };

    
  @override
  Widget build(BuildContext context) {
    final list=accessOptions.entries.toList();
    return SizedBox(
      width: double.infinity,
      child:  Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
         const Text('اختر مدة صلاحية الوصول',style: TextStyle(color:Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),
         const SizedBox(height: 16,),
         ...List.generate(list.length,(index)=>
         Padding(
           padding:  EdgeInsets.only(bottom: index==list.length-1?0:12),
           child: _Selectcard(index: index, isselect: index==widget.selectionindex, 
           ontap:widget.ontap, title: list[index].key,descreption: list[index].value, isregected: widget.isregected,),
         )
         ),
         if(widget.selectionindex==2)
         Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
          
          SizedBox(height: 12,),
          Padding(
            padding: const EdgeInsets.only(bottom: 8),
            child: Text('أدخل مدة الصلاحية',style: TextStyle(color: Color(0xff475569),fontSize: 12,fontWeight: FontWeight.w600),),
          ),
          Form(
            key: widget.globalKey,
            child:  Textfeild(controller: widget.controller, isSubmitted: widget.isSubmitted, onChanged: widget.onChanged,validator:  (value){
                if(value==null || value.trim().isEmpty) {
                  return 'يرجى إدخال مدة الصلاحية';
                }else{
                final v=int.parse(value);
                if(v<=0 ) {
                  return 'يرجى إدخال عدد أيام صحيح أكبر من 0';
                }
                else if(v>90){
                  return 'الحد الأقصى لمدة الصلاحية هو 90 يوماً';
                }
               }
               return null;
               },))
         
          
         ],)

        

        ],
      ),
    );
  }
}

class _Selectcard extends StatelessWidget {
   final bool isselect;
   final int index;
   final String title,descreption;
   final Function ontap;
   final bool isregected;
   const _Selectcard({ required this.isselect,required this.ontap,required this.index, required this.title, required this.descreption,required this.isregected});
  @override
  Widget build(BuildContext context) {
    return     GestureDetector(
      onTap:isregected?null: (){ontap(index);} ,
      child:AnimatedContainer(
      curve: Curves.easeOut,
        padding:EdgeInsets.all(12),
        duration: const Duration(milliseconds: 300),
        decoration: BoxDecoration(
          border: Border.all(color: Color(isselect?0xff2B6CB0: 0xffE2E8F0)),
          borderRadius: BorderRadius.circular(12),
          color: isselect?const Color(0xffD9E5EF):const Color(0xffFFFFFF),
          ),
        child:Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            
            SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/${isselect?'famicons_radio-button-on':'famicons_radio-button-off-sharp'}.svg',colorFilter:isregected? ColorFilter.mode(Color(0xff94A3B8), BlendMode.srcIn):null,),
            const SizedBox(width: 12,),
           Expanded(
             child:  Column(
              crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text.rich(TextSpan(text: title,style: TextStyle(color: Color(isregected?0xff94A3B8 :0xff0B192C),fontWeight: FontWeight.w600),
                  children: [TextSpan(text:index==0? ' (الافتراضي)':'' ,style:TextStyle(color: Color(0xff94A3B8),fontWeight: FontWeight.w400))]),),
                  const SizedBox(height: 4,),
                  Text(descreption,style: TextStyle(color: Color(isregected?0xff94A3B8: 0xff475569),fontSize: 12),)
                ],
              ),
           )

          ],
        )
      ) ,);

  }
}