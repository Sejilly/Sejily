import 'package:flutter/material.dart';
import 'package:flutter_svg/flutter_svg.dart';

class Buttonn extends StatelessWidget {
  final Function()? onPressed;
  final String text;
  final bool canpressed;
  final double width;
  final bool backcolor;
  final bool isloading;
  final bool isregectedbottun;
  final bool isgreen;
  const Buttonn({this.isloading=false,this.backcolor=true,required this.width,this.canpressed=true,required this.text,required this.onPressed,super.key,  this.isregectedbottun=false,  this.isgreen=false});


  @override
  Widget build(BuildContext context) {
    return SizedBox(
        height: 48,
        width: width,
        child: ElevatedButton(
                  style: ElevatedButton.styleFrom(
                    backgroundColor:canpressed? Color(isloading?0xff164A78: backcolor?isregectedbottun?0xffB91C1C:isgreen?0xff146851 :0xff102A43:0xffF8FAFC):const Color( 0xffE2E8F0),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12), side:isloading||backcolor?BorderSide.none: BorderSide(color:Color(isregectedbottun? 0xffEF4444:0xff2B6CB0)))),
                  onPressed:isloading || !canpressed ? null: onPressed,
                  child: Row(
                    mainAxisSize: MainAxisSize.min,
                    mainAxisAlignment: MainAxisAlignment.center,
                    crossAxisAlignment: CrossAxisAlignment.center,
                    children: [
                      Text(text ,style: TextStyle(fontWeight:FontWeight.w600,fontSize: 16,color:canpressed? Color(isloading?0xff94A3B8 :backcolor?0xffFFFFFF:isregectedbottun?0xffEF4444 :0xff2B6CB0):Color( 0xff94A3B8) ),),
                      if(isloading)...[SizedBox(width: 10,),
                      SvgPicture.asset("assets/images/icons/auth/isloading.svg")]
                    ],
                  )),
      );
        
    }
    }