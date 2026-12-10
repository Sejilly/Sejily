import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitioncubit.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestcubit.dart';
import 'package:mobile/medical_checkups/pages/incomingexamination.dart';
import 'package:mobile/medical_checkups/pages/mytests.dart';
import 'package:mobile/medical_checkups/widgets/search.dart';
import 'package:mobile/medical_checkups/widgets/selectcard.dart';

class MedicalCheckupsScreen extends StatefulWidget {
  final  bool isnotification;
  final int?  submissionId;
   MedicalCheckupsScreen({this.submissionId,super.key,this.isnotification=false});

  @override
  State<MedicalCheckupsScreen> createState() => _MedicalCheckupsScreenState();
}

class _MedicalCheckupsScreenState extends State<MedicalCheckupsScreen> {
  String fillter='الكل';
  Timer?_debounce;
  TextEditingController _controller=TextEditingController();
  late int selectionindex;
  bool isempty=false;
  String get _type=>fillter=='الكل'?'both':fillter=='أشعة'?'Radiology':'Laboratory';
 Future< void> _load()async{
    if(selectionindex==1){
     await context.read<Incomingeximanitioncubit>().load(search: _controller.text.trim(),type: _type);
    }
     else if(selectionindex==0){
      await context.read<Mytestscubit>().load(type: _type,search: _controller.text.trim());
  }

  }
  @override
  void initState() {
// TODO: implement initState
    super.initState();
    selectionindex=widget.isnotification?1:0;
    context.read<Incomingeximanitioncubit>().load(type: 'both');
    context.read<Mytestscubit>().load(type: 'both');
    _controller.addListener((){
      _debounce?.cancel();
      
      _debounce=Timer(Duration(milliseconds: 500), _load);

    });

  }
  @override
  void dispose() {
    _debounce?.cancel();
    _controller.dispose();
    // TODO: implement dispose
    super.dispose();
  }
  @override
  Widget build(BuildContext context) {

    return  SafeArea(child: Scaffold(
      body: Padding(
        padding: const EdgeInsets.only(left: 24,top: 12,right: 24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('الفحوصات',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),),
          
        
           Padding(
             padding: const EdgeInsets.symmetric(vertical: 20),
             child: Row(
              children: [Expanded(child: Search( hintText: 'ابحث بإسم الفحص أو المركز...',  controller:_controller ,onSubmitted: (){_debounce?.cancel(); _load();},)),
              SizedBox(width: 8,),
              Theme(
                data: ThemeData(
                  highlightColor: Colors.transparent,
                ),
                child: PopupMenuButton(
                  initialValue:fillter ,
                  offset: Offset(0, 56),
                  elevation: 10,
                  constraints: BoxConstraints.tightFor(width: 99),
                  shadowColor: const Color(0xff000000).withOpacity(.70),
                  color: const Color(0xffffffff),
                  shape: const RoundedRectangleBorder(borderRadius: BorderRadius.only(topRight: Radius.circular(12),bottomLeft: Radius.circular(12) ,bottomRight:  Radius.circular(12))),
                  onSelected: (value) {
                    setState(() {
                      fillter=value;
                    });
                    _load();
                    
                  }
                  ,itemBuilder:(context)=>['الكل','أشعة','تحاليل'].map((e)=>
                  PopupMenuItem(
                   height: 30,
                    padding: EdgeInsets.only(left: 8,right: 12,),value: e, child: Text(e,style: TextStyle(color: Color(e==fillter?0xff2B6CB0:0xff475569),fontSize: 12,fontFamily: 'Vazirmatin'),))).toList(),
                  child: SvgPicture.asset('assets/images/icons/medical_checkups/hugeicons_filter-vertical.svg'),),
              ),
             ],
             ),
             
           ),
           Row(children: [
           Expanded(child: Selectcard(isselect: selectionindex==0, ontap: (int value){setState(() { selectionindex=value;}); _load();}, index: 0, title: 'سجل فحوصاتي',)),
           SizedBox(width: 8,),
           Expanded(child: Selectcard(incoming:context.select((Incomingeximanitioncubit c) =>c.pendingSubmissionCount ,),isselect: selectionindex==1, ontap: (int value){{setState(() {selectionindex=value;}); _load();}}, index: 1, title: 'فحوصات واردة',))],),
           SizedBox(height: 18,),
           if(selectionindex==1)
           Expanded(child: Incomingexamination(isnotification: widget.isnotification,submissionId: widget.submissionId, load:_load,)),
           if(selectionindex==0)
           Expanded(child: Mytests(load: _load,))
            
          ],
        ),
      ),
    ));
  }
}