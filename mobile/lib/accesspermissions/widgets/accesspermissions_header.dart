import 'package:flutter/material.dart';

class AccesspermissionsHeader extends StatelessWidget {
  final List types;
  final  int selectionoption;
  final Function ontap;

   AccesspermissionsHeader({required this.selectionoption,required this.types,super.key, required this.ontap});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding:const EdgeInsets.only(top: 12,right: 24,left: 24,bottom: 24),
      width: double.infinity,
      
      decoration:const BoxDecoration(
        borderRadius:BorderRadius.only(bottomLeft: Radius.circular(36),bottomRight: Radius.circular(36)),
        gradient: LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color(0xffffffff),Color(0xffD9E5EF)])
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
         
        children: [
           const Text('أذونات الوصول',style: TextStyle(color: Color(0xff0B192C),fontWeight: FontWeight.w600,fontSize: 18),),
           const SizedBox(height: 24,),
           Container(
            height: 44,
            padding:const EdgeInsets.all(4),
            decoration: BoxDecoration(
              color:const Color(0xffffffff),
              borderRadius: BorderRadius.circular(25)
            ),
            child:Row(
              children: List.generate(types.length, (index)=> Expanded(child: _Selectcard(isselect: index==selectionoption, ontap: ontap, text: types[index], index: index))),
            )
           )
        ],
      ),
    );
  }
}

class _Selectcard extends StatelessWidget {
   final bool isselect;
   final int index;
   final String text;
   final Function ontap;

   const _Selectcard({required this.isselect,required this.ontap,required this.text,required this.index});
  @override
  Widget build(BuildContext context) {
    return     GestureDetector(
      onTap:(){ontap(index);} ,
      child:AnimatedContainer(
      
        padding:EdgeInsets.symmetric(vertical: 4,horizontal: 2),
        duration: const Duration(milliseconds: 300),
        decoration: BoxDecoration(
          
          borderRadius: BorderRadius.circular(25),
          color: isselect?const Color(0xffD9E5EF):const Color(0xffFFFFFF),
          ),
        child:Center(child: Text(text,style: TextStyle(color: Color(isselect?0xff2B6CB0:0xff475569),fontWeight: isselect?FontWeight.w600:FontWeight.w400),))
      ) ,);

  }
}
