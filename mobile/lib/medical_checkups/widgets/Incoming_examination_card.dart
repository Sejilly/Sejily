import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionmodel.dart';
import 'package:mobile/medical_checkups/widgets/Incoming_examinations_item_card.dart';
import 'package:mobile/medical_checkups/widgets/typeexmanation.dart';

class IncomingExaminationCard extends StatefulWidget {
  final Incomingeximanitionmodel item;
  final bool isexpanded;
 
   const IncomingExaminationCard({super.key, required this.item,required this.isexpanded});

  @override
  State<IncomingExaminationCard> createState() => _IncomingExaminationCardState();
}

class _IncomingExaminationCardState extends State<IncomingExaminationCard> {
  
 late bool _isexpanded;
  
  int get numpending =>widget.item.examinations.where((e)=>e.status=='Pending').length;
  int get numVerified=>widget.item.examinations.where((e)=>e.status=='Verified').length;
  int get numNotAccepted=>widget.item.examinations.where((e)=>e.status=='NotAccepted').length;
   
  @override
  void initState() {
    // TODO: implement initState
    super.initState();
    _isexpanded=widget.isexpanded;
  }
  @override
  Widget build(BuildContext context) {
     
    
     
     return Padding(
    padding: EdgeInsets.only(bottom: 12),
    child: AnimatedSize(
      duration: Duration(milliseconds: 300),
      curve: Curves.easeOut,
      alignment: Alignment.topCenter,
      child: AnimatedContainer( 
          width: double.infinity,
          curve: Curves.easeOut,
          duration:const Duration(milliseconds: 300),
          padding:const EdgeInsets.all(12),
          decoration: BoxDecoration(
            color: Color(_isexpanded?0xffF1F5F9:0xffffffff),
            borderRadius: BorderRadius.circular(8),
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              GestureDetector(
                behavior: HitTestBehavior.opaque,
                onTap: () {
                 setState(() {
                   _isexpanded=!_isexpanded;
                 }); 
                },
                child: Column(
                  children: [
                    Row(
                      mainAxisAlignment:MainAxisAlignment.spaceBetween,
                      children: [
                         Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                             Padding(padding:EdgeInsets.symmetric(vertical: 8),
                            child:Text(widget.item.centerName ,style: TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),),
                             Text('تاريخ الإرسال . ${Functionstimedate.dateslassh(widget.item.sentAt)}  |   ${widget.item.examinations.length} ملفات ' ,style: TextStyle(color: Color(0xff475569),fontSize: 12),),
                            ],
                          ),
                        ),
                          Row(
                            children: [
                              Typeexmanation(type: widget.item.type=='Laboratory'?'تحاليل':'أشعة',),
                                const SizedBox(width: 8,),
                               SvgPicture.asset('assets/images/icons/medical_checkups/${_isexpanded?'open':'close'}.svg',)
                            ],
                          ),
                
                        
                    
                      ],
                    ),
                    if(widget.item.verificationExpired)
                    Padding(
                      padding: const EdgeInsets.only(top: 16),
                      child: Container(
                        width: double.infinity,
                        padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 12),
                        decoration: BoxDecoration(
                          borderRadius: BorderRadius.circular(8),
                        
                          color: Color(0xffFFFBEB ),border: Border.all(color: Color(0xffF59E0B ))),
                        
                        child:Row(
                          children: [
                            SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/Frame 1.svg',width: 24,),
                            const SizedBox(width: 8,),
                            
                            Expanded(child: Text( 'انتهت مدة التحقق ولم تُضف الملفات لسجلك.',style: TextStyle(color: Color(0xff475569 ),fontSize: 12),),)
                            ],
                        ) ,),
                    ),
                    if(!_isexpanded&&!widget.item.verificationExpired)
                    Column(
                      children: [
                        const Divider(height: 24,thickness: 1 ,color: Color(0xffE2E8F0),),
                        IntrinsicHeight(
                      child: Row(
                        mainAxisAlignment:(numpending>0&&numVerified>0&&numNotAccepted>0)? MainAxisAlignment.spaceBetween:MainAxisAlignment.start,
                        
                        children: [
                          if(numpending>0)
                          Flexible(child: Text('$numpending ملف ينتظر قرارك ',style: const TextStyle(color: Color(0xffD97706),fontSize: 12),)),
                          if(numpending>0&&(numNotAccepted>0||numVerified>0))
                           VerticalDivider(width: numpending>0&&((numNotAccepted>0&&numVerified==0)||(numVerified>0&&numNotAccepted==0))?32:0,thickness: 1,color: Color(0xffE2E8F0),),
                          if(numVerified>0)
                          Flexible(child: Text('$numVerified ملف أُضيف للسجل',style: const TextStyle(color: Color(0xff047857),fontSize: 12),)),
                          if(numVerified>0&&numNotAccepted>0)
                           VerticalDivider(width:numVerified>0&&(numNotAccepted>0&&numpending==0)?32: 0,thickness: 1,color: Color(0xffE2E8F0),),
                          if(numNotAccepted>0)
                           Flexible(child: Text('$numNotAccepted ملف مرفوض',style: const TextStyle(color: Color.fromARGB(255, 37, 40, 43),fontSize: 12),)),
                
                        ],
                      ),
                    )
                      ],
                    ),
      
                    
                  ],
                ),
              ),
              if(_isexpanded)
              ...List.generate(widget.item.examinations.length, (index)=>
              Column(
                children: [
                  if(index==0)
                  const SizedBox(height: 16,),
                  IncomingExaminationsItemCard(submissionId: widget.item.submissionId,fileId: widget.item.examinations[index].fileId,iswating: widget.item.examinations[index].status=='Pending', isnotrelevant: widget.item.examinations[index].status=='NotAccepted', isadded: widget.item.examinations[index].status=='Verified', title:widget.item.examinations[index].examName , date: widget.item.examinations[index].procedureDate, isexpired: widget.item.examinations[index].status=='Expired',),
                  if(index!=widget.item.examinations.length-1)
                  const SizedBox(height: 8,)
                ],
              ))
            ],
          ),
          ),
    ));
  }
}