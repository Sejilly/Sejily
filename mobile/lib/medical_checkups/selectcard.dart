import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';

class Selectcard extends StatelessWidget {
   final bool isselect;
   final int index;
   final String title;
   final Function ontap;
   
   const Selectcard({super.key,  required this.isselect,required this.ontap,required this.index, required this.title,});
  @override
  Widget build(BuildContext context) {
    return     GestureDetector(
      onTap: (){ontap(index);} ,
      child:AnimatedContainer(
      curve: Curves.easeOut,
        padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 16),
        duration: const Duration(milliseconds: 300),
        decoration: BoxDecoration(
        
          borderRadius: BorderRadius.circular(25),
          color: isselect?const Color(0xffD9E5EF):const Color(0xffF1F5F9),
          ),
        child:Center(child: Text(title,style: TextStyle(color: Color(isselect?0xff2B6CB0:0xff475569),),))
      ) ,);

  }
}