import 'package:flutter/material.dart';

class Selectcard extends StatelessWidget {
   final bool isselect;
   final int index;
   final String title;
   final Function ontap;
   final  int incoming;
   
   const Selectcard({super.key,  required this.isselect,required this.ontap,required this.index, required this.title, this.incoming=0,});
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
        child:Center(child: Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(title,style: TextStyle(color: Color(isselect?0xff2B6CB0:0xff475569),),),
            if(incoming>0)
            SizedBox(width: 8,),
            if (incoming>0)
            Container(
              
              padding: EdgeInsets.all(7),
              decoration: BoxDecoration(color: const Color(0xff2B6CB0),shape: BoxShape.circle),

              child: Text('$incoming',style: const TextStyle(color: Colors.white,fontSize: 12,fontWeight: FontWeight.w600),),
            )
          ],
        ))
      ) ,);

  }
}