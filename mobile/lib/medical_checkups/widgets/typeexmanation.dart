import 'package:flutter/material.dart';

class Typeexmanation extends StatelessWidget {
  final String type;
  const Typeexmanation({super.key, required this.type});

  @override
  Widget build(BuildContext context) {
    return Container(
        padding:const EdgeInsets.symmetric(vertical: 4 ,horizontal: 8),
        decoration: BoxDecoration(color: Color(type=='تحاليل'?0xffF0F5F9:0xffF0EAFE),borderRadius: BorderRadius.circular(8)),
        child: Text(type,style: TextStyle(color: Color(type=='تحاليل'?0xff2B6CB0:0xff7651B5),fontSize: 12,fontWeight: FontWeight.w600),),);

  }
}