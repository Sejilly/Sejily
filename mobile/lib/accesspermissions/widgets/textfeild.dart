import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

class Textfeild extends StatefulWidget {
  final TextEditingController controller;
  final bool isSubmitted;
  final String? Function(String?)? validator;
   final Function onChanged;
  const Textfeild({super.key, required this.controller, required this.isSubmitted, this.validator, required this.onChanged});
 
  @override
  State<Textfeild> createState() => _TextfeildState();
}

class _TextfeildState extends State<Textfeild> {
  late  FocusNode foucs;
  bool f=false;
  late bool hidden=true;
   bool haserror=false;
   String? errorMessage;
   void initState() {
  
    super.initState();
    foucs=FocusNode();
    if(mounted){
     widget.controller.addListener(() 
      {if(widget.isSubmitted&&mounted){
     setState(() {
       
           errorMessage = widget.validator?.call(widget.controller.text);
           haserror = widget.isSubmitted && errorMessage != null;
        });
      }});
     foucs.addListener((){
       setState(() {
       if (mounted) {
      setState(() {
        f = foucs.hasFocus;
      });
    } 
      }
    );
     });}
     
  }
  @override
  void dispose() {
    
    super.dispose();
    foucs.dispose();
  }
  @override
  Widget build(BuildContext context) {
        errorMessage = widget.validator?.call(widget.controller.text);
           haserror = widget.isSubmitted && errorMessage != null;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        SizedBox(
          height: 50,
          child: TextFormField(
            onChanged: (value) {
              widget.onChanged(value);
            },
              autovalidateMode:widget.isSubmitted?AutovalidateMode.onUserInteraction:AutovalidateMode.disabled,
               style: const TextStyle(color:Color(0xff0B192C),fontSize: 14),
               validator:widget.validator,
            controller: widget.controller,
            maxLength: 2,
             keyboardType: TextInputType.number,
             inputFormatters:  [FilteringTextInputFormatter.digitsOnly,LengthLimitingTextInputFormatter(2)],
             focusNode: foucs,
            decoration: InputDecoration(
              constraints: const BoxConstraints(
                          maxHeight: 44,
                          minHeight: 44
                        ),
               errorStyle: const TextStyle(height: 0,fontSize: 0),
               counterText: "",
               isDense: true,
               filled: true,
               fillColor: Color(0xffffffff),
              contentPadding: EdgeInsets.symmetric(vertical: 12,horizontal: 16),
              focusedBorder:OutlineInputBorder(
                            borderSide: BorderSide(color:  Color(0xff2B6CB0)),
                            borderRadius: BorderRadius.circular(8)),
              enabledBorder:OutlineInputBorder(
                            borderRadius: BorderRadius.circular(8),
                            borderSide:  BorderSide(color:  Color(0xffCBD5E1)) ),
              errorBorder: OutlineInputBorder(
                            borderSide: BorderSide(color: Color(0xffB91C1C)),
                            borderRadius: BorderRadius.circular(8)
                          ),
                          focusedErrorBorder: OutlineInputBorder(
                            borderSide: BorderSide(color: Color(0xffB91C1C)),
                            borderRadius: BorderRadius.circular(8)
                          ),
              hintText:'بحد أقصى 90 يوم',
              hintStyle: const TextStyle( color:  Color(0xff94A3B8)),
              
            ),
          ),
        ),
        haserror? Text( errorMessage!,style: TextStyle(color: Color(0xffB91C1C),fontSize: 12),):SizedBox.shrink(),
      ],
    );
  }
}