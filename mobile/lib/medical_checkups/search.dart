

import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/auth/model/icd11model.dart';

class Search extends StatefulWidget {
  
  final String hintText;
  final Function(bool)? onFocusChange;
  final TextEditingController controller;
  final List<Icd11model> suggestions ;
  final List<Icd11model>? selectedItems;
  final Function(List<Icd11model>)? onChanged;
  final bool lastpadding;
  final bool odd;
  final List<String>?result;


  final bool optional;
  const Search({ this.result,this.odd=false,this.lastpadding=true, this.onChanged,required this.selectedItems,this.optional=false,required this.hintText,required this.suggestions,required this.controller,this.onFocusChange,super.key});

  @override
  State<Search> createState() => _SearchState();
}

class _SearchState extends State<Search> {
  late FocusNode _focusNode;
  bool foucss=false;
 List<Icd11model> filtereditem=[];
 @override
  void initState(){
    super.initState();
   filtereditem=widget.suggestions;
   _focusNode=FocusNode();
   _focusNode.addListener((){
     if (mounted)
    setState(() {

      foucss=_focusNode.hasFocus;
    });
   });
  
    
  }
  @override
  void dispose() {
    // TODO: implement dispose
   
    _focusNode.dispose();
     super.dispose();
  }
  @override
  void didUpdateWidget(covariant Search oldWidget) {
    // TODO: implement didUpdateWidget
    super.didUpdateWidget(oldWidget);
    if(oldWidget.suggestions!=widget.suggestions){
    
        filtereditem = widget.suggestions;

     
    }
  }
  
  void toggle(Icd11model item){
    final List<Icd11model> update=List.from(widget.selectedItems??[]);
    if(update.contains(item)){
      update.remove(item);
    }
    else{
      update.add(item);
    }
    if( widget.onChanged!=null)
    widget.onChanged!(update);
  }
  void addCustom(){
   final String text=widget.controller.text.trim();
   if(text.isEmpty)return;
   if(widget.result!=null){
   if ( !widget.result!.contains(text)){
    setState(() {
       widget.result!.add(text);
       widget.controller.clear();
    });
   
   }
   }
  }

  
  void onchange(String text){
    if(text.trim().isEmpty){
      setState(() {
         filtereditem=widget.suggestions;
      });
     
    }
    else{
      setState(() {
        filtereditem=widget.suggestions.where((item)=>item.arabtitle.toLowerCase().replaceAll(RegExp(r'[\u064B-\u065F\u0670\u0640]'), '').contains(text.toLowerCase().replaceAll(RegExp(r'[\u064B-\u065F\u0670\u0640]'), ''))).toList();
      });
    }
    if(!_menu.isOpen)openmenu();
  }
  
  
  MenuController _menu=MenuController();
  bool isopen=false;
  bool _reserve = false;
  GlobalKey _safespace=GlobalKey();
  void openmenu(){
    if(_menu.isOpen)return;
    setState(() {
      _reserve=true;
    });
    
    WidgetsBinding.instance.addPostFrameCallback((callback)async{
      if (!mounted) return;
      final c=_safespace.currentContext;
       if(c!=null&&c.mounted){
      await Scrollable.ensureVisible(c,curve: Curves.fastOutSlowIn,
      duration: Duration(milliseconds: 100),alignmentPolicy: ScrollPositionAlignmentPolicy.keepVisibleAtEnd);
    }
    if(mounted&&!_menu.isOpen){
          _menu.open();

    }
    }
    );
   
    
  }
  @override
  Widget build(BuildContext context) {
    debugPrint('}: suggestions=${widget.suggestions.length} filtered=${filtereditem.length}');
    final select=widget.selectedItems??[];
    return SizedBox(
      height: 44,
      width: double.infinity,
      child:
           
            TextField(
                        controller: widget.controller,
                        onChanged: onchange,
                        onTap: () {
                        
                          },
                        
                        focusNode: _focusNode,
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