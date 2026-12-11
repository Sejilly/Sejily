

import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';

class Search extends StatefulWidget {
  
  final String hintText;
  final  VoidCallback onSubmitted;
  final TextEditingController controller;
  
 


  
  const Search({ required this.hintText,required this.controller,super.key, required this.onSubmitted});

  @override
  State<Search> createState() => _SearchState();
}

class _SearchState extends State<Search> {


  

  @override
  Widget build(BuildContext context) {
    
    return SizedBox(
      height: 44,
      width: double.infinity,
      child:
           
            TextField( onSubmitted:(v){widget.onSubmitted();},
                        controller: widget.controller,
                       textInputAction: TextInputAction.search,
                        style: const TextStyle(color:Color(0xff0B192C),fontSize: 14),
                        cursorColor: const Color(0xff2B6CB0),
                        decoration:InputDecoration(
                          
                          prefixIcon: Padding(
                            padding: const EdgeInsets.only(top: 12,right: 16,left: 8,bottom: 12),
                            child: SvgPicture.asset('assets/images/icons/auth/akar-icons_search.svg',width: 18,),
                          ),
                        isDense: true,
                        hintText: widget.hintText, // لو الحقل مخصص للـ Custom Results
                        hintStyle: TextStyle(color: Color(0xff94A3B8)),
                        contentPadding:EdgeInsets.symmetric(horizontal:16 ,vertical:12 ),
                        filled: true,
                        fillColor: const Color(0xffF8FAFC),
                        border: InputBorder.none,
                        enabledBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(8),
                          borderSide: const BorderSide(color: Color(0xffCBD5E1))
                        ),
                        focusedBorder: OutlineInputBorder(
                        borderSide: const BorderSide(color:  Color(0xff2B6CB0)),
                        borderRadius: BorderRadius.circular(8),),
                        disabledBorder: InputBorder.none,
                        errorBorder: InputBorder.none,
                                
                        
                                                ))
        
        
        
      
      
      
      );
    
  }
}