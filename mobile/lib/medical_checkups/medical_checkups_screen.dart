import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/medical_checkups/search.dart';
import 'package:mobile/medical_checkups/selectcard.dart';

class MedicalCheckupsScreen extends StatefulWidget {
  const MedicalCheckupsScreen({super.key});

  @override
  State<MedicalCheckupsScreen> createState() => _MedicalCheckupsScreenState();
}

class _MedicalCheckupsScreenState extends State<MedicalCheckupsScreen> {
  TextEditingController _controller=TextEditingController();
  int selectionindex=0;
  @override
  Widget build(BuildContext context) {

    return  SafeArea(child: Scaffold(
      body: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 24,vertical: 12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('الفحوصات',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),),
          

           Padding(
             padding: const EdgeInsets.symmetric(vertical: 20),
             child: Row(
              children: [Expanded(child: Search(selectedItems: [], hintText: 'ابحث بإسم الفحص أو المركز...', suggestions: [], controller:_controller ,)),
              SizedBox(width: 8,),
              GestureDetector(child: SvgPicture.asset('assets/images/icons/medical_checkups/hugeicons_filter-vertical.svg'),)],
             ),
             
           ),
           Row(children: [
           Expanded(child: Selectcard(isselect: selectionindex==0, ontap: (int value){setState(() {
             selectionindex=value;
           });}, index: 0, title: 'سجل فحوصاتي',)),
           SizedBox(width: 8,),
           Expanded(child: Selectcard(isselect: selectionindex==1, ontap: (int value){{setState(() {
             selectionindex=value;
           });}}, index: 1, title: 'فحوصات واردة',))],)
          ],
        ),
      ),
    ));
  }
}