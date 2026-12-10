
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/examcubit.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/exammodel.dart';
import 'package:mobile/medical_checkups/cubitstates/examdetailes/examstates.dart';
import 'package:mobile/medical_checkups/pages/ai_checkup_explanation.dart';
import 'package:mobile/medical_checkups/pdfserver.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/examination_details_header.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/exmanationdetails_card.dart';
import 'package:mobile/medical_checkups/widgets/filecard.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/loadeing.dart';
import 'package:mobile/navigationbar.dart';

class ExaminationDetails extends StatefulWidget {
  final int fileId;
  const ExaminationDetails({super.key, required this.fileId,});

  @override
  State<ExaminationDetails> createState() => _ExaminationDetailsState();
}

class _ExaminationDetailsState extends State<ExaminationDetails>  with SingleTickerProviderStateMixin{

  bool _isopen=false;
    Explainerrorenum? explaneerror;
    String _actionmassege(Pfdresult Action){
              switch (Action){
                
         
                case Pfdresult.notfound:return 'الملف غير موجود';
                case Pfdresult.noInternet:return 'تحقق من الاتصال بالانترنت';
                case Pfdresult.policy :return 'ليس لديك صلاحية لهذا الإجراء';
                case Pfdresult.unauthorized:return  'انتهت الجلسة، سجلي الدخول من جديد';
                default :return 'تعذر فتح الملف';
              }} 
  String _explainErrorMessage(Explainerrorenum result){
    switch(result){
      case Explainerrorenum.noInternet:
      return 'تحقق من الاتصال بالإنترنت';
      case Explainerrorenum.aiserverfailed:
      case Explainerrorenum.server:
      return 'تعذر استخراج النتيجة، حاول مرة أخرى.';
      case Explainerrorenum.conflict:
      return 'طلب الشرح قيد التنفيذ بالفعل';
      case Explainerrorenum.reachedlimit:
      return 'تم الوصول للحد المسموح من طلبات الشرح، حاول لاحقًا';
      case Explainerrorenum.wrongpolicy:
      return 'ليس لديك صلاحية لتوليد شرح لهذا الملف';
      case Explainerrorenum.notfound:
      return 'ملف الفحص غير موجود';
    
      default:
      return "تعذر توليد الشرح حاليًا، حاول مرة أخرى.";
      
    }
  }
  Future<void> _open({required int fileId,required String filename})async{
   if(_isopen)return;
   setState(() {
     _isopen=true;
   });
   final result=await Pdfserver.download(fileId: fileId, filename: filename);
   if(!mounted)return;
   setState(() {
     _isopen=false;
   });
  if(result!=Pfdresult.success){
     ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(_actionmassege(result),style: const TextStyle(color: Color(0xff475569)),textAlign: TextAlign.center,)));
  }
  }
  void unauthorized(){
    Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
                                 transitionDuration: const Duration(milliseconds: 300),
                            reverseTransitionDuration: const Duration(milliseconds: 300),
                            transitionsBuilder: (context, animation, secondaryAnimation, child) {
                              return FadeTransition(
                                opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                child: child,);
                                
                            },
                            pageBuilder:(_, animation, animationn){
                              return const AuthTypeScreen();
                              
                            } ),(route)=>false );
  }
  String? _bannertext(ExamDetails item){
 if(explaneerror!=null) return _explainErrorMessage(explaneerror!);
 if(item.processing.isProcessing)return 'جاري تجهيز النتيجة';
 if( item.processing.isFailed||item.processing.isLowConfidence) return item.processing.message;
 if(item.explainButton.isDisabled)return item.explainButton.message;
 return null;
  }
  
   late AnimationController _load;
   @override
  void initState() {
    // TODO: implement initState
    super.initState();
    context.read<Examcubit>().load(fileId: widget.fileId);
    _load=AnimationController(vsync: this,duration: const Duration(milliseconds:1500 ));
  }
   @override
  void dispose() {
    // TODO: implement dispose
    _load.dispose();
    super.dispose();
  }
  @override
  Widget build(BuildContext context) {
    return PopScope(
       canPop: Navigator.canPop(context),
      onPopInvokedWithResult: (didPop, result) {
        
        if(!didPop){
          Navigator.pushAndRemoveUntil(context,MaterialPageRoute(builder: (_)=> Navigationbar()), (route)=>false);
        }
      },
      child: SafeArea(child: Scaffold(
        body: BlocBuilder<Examcubit,Examstates>(
          builder: (BuildContext context, state) {  
           

            if(state is ExamLoded)
           {final item=state.item;
           final bannertext=_bannertext(item);
           final  error=explaneerror==Explainerrorenum.error||explaneerror==Explainerrorenum.server||explaneerror==Explainerrorenum.aiserverfailed;
             return LayoutBuilder(builder:(context, constraints) => 
          SingleChildScrollView(
            physics: AlwaysScrollableScrollPhysics(),
            child: ConstrainedBox(
              constraints:BoxConstraints(minHeight: constraints.maxHeight),
              child: Column(
                 mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [   
                  Column(
                    children: [
                      const ExaminationDetailsHeader(hiddenstatus: true,  pagename: 'تفاصيل الفحص',),
                      Padding(padding:const EdgeInsets.only(right:  24,left: 24,top: 24,bottom: 24),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                     
                      ExmanationdetailsCard(linkedOrderId:item.linkedOrderId ,type: item.examType=='Laboratory'?'تحاليل':"أشعة",centerName: item.centerName, examinationname: item.examName,  doctorname:item.linkedOrderDoctorName, examinationdate:item.procedureDate,),
                     
                      const SizedBox(height: 20,),
                      const Text('ملف الفحص',style: TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),
                     
                      Padding(
                      padding:const EdgeInsets.only(top: 12,),
                      child:Container(
                       
                        padding:const EdgeInsets.only(top: 12,bottom: 12,right: 12,left: 16),
                        decoration: BoxDecoration(gradient:(state.explaining||item.labResults!=null||item.radiology!=null)? const LinearGradient(begin:Alignment.centerRight,end: Alignment.centerLeft,colors: [Color(0xffF0F5F9),Color(0xffEFF8F5),Color(0xffF0F5F9)]):null,color:state.explaining||item.labResults!=null||item.radiology!=null? null:Colors.white,borderRadius:BorderRadius.circular(8),border:state.explaining||item.labResults!=null||item.radiology!=null?null: Border.all(color: Color(0xffCBD5E1),width: .5)),
                        child:  Column(
                          children: [
                            Opacity(
                              opacity: _isopen?0.5:1,
                              child: GestureDetector(
                                onTap: (){
                                  _open(fileId: item.examFileId, filename: '${item.examName}_${item.procedureDate.toIso8601String().substring(0,10)}_${item.centerName}.pdf');
                                },
                                child: Filecard(filename:'${item.examName}_${item.procedureDate.toIso8601String().substring(0,10)}_${item.centerName}.pdf',canresponce: true, canload: true,)),
                            ),
                          if(state.explaining||item.labResults!=null||item.radiology!=null)
                           Padding(
                             padding: const EdgeInsets.only(top: 20),
                             child: AnimatedContainer(
                               width: double.infinity,
                              duration: const Duration(milliseconds: 300),
                              padding:const EdgeInsets.all(16),
                              decoration: BoxDecoration(borderRadius: BorderRadius.circular(8),color: Colors.white),
                              child : state.explaining? const Loadeing():AiCheckupExplanation(item:item)),
                           )
                          ],
                        ),
                      ) ,),
                      if(bannertext!=null)
                      Padding(
                        padding: const EdgeInsets.only(top: 16),
                        child: Container(
                                      width: double.infinity,
                                      padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 12),
                                      decoration: BoxDecoration(color: Color(error?0xffFEF2F2 :0xffFFFBEB),borderRadius: BorderRadius.circular(12),border: Border.all(color: Color(error? 0xffEF4444 :0xffF59E0B)),),
                                      child:Row(
                                        children: [
                                          SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/Frame ${error?3:1}.svg'),
                                          const SizedBox(width: 8,),
                                          Expanded(child: Text(bannertext,style: TextStyle(color: Color(error?0xffB91C1C: 0xff475569)),))],
                                      ) ,),
                      )
                      
                    ],
                  ),),
          
                    ],
                  ),
                  if(item.explainButton.isEnable||state.explaining)
                  Container(
                    padding: const EdgeInsets.all(24),
                    decoration: BoxDecoration(boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(.10),blurRadius: 15)],color: Color(0xffffffff),borderRadius: BorderRadius.only(topLeft: Radius.circular(24),topRight: Radius.circular(24))),
                    child:GestureDetector(
                      onTap: ()async {
                        if(state.explaining)return;
                        setState(() {
                          explaneerror=null;
                        });
                        if(!state.explaining)
                        {setState(() {
                          
                           _load.repeat();
                        });
                          final result =await context.read<Examcubit>().explain(fileId: item.examFileId);

                          if(!mounted) return;
                          _load.stop();
                           if(result==Explainerrorenum.unauthorized){
                            unauthorized();
                            return;
                           }
                        setState(() {
                         explaneerror=result== Explainerrorenum.success?null:result;
                           
                          
                        });
        
                        }

                      },
                      child: Container(
                        height: 48,
                        decoration: BoxDecoration(borderRadius: BorderRadius.circular(12),gradient: LinearGradient(colors: [Color(0xff2B6CB0),Color(0xff25816A)])),
                        child: Row(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            state.explaining?
                            RotationTransition(
                             turns:_load , 
                            
                             child:SvgPicture.asset('assets/images/icons/medical_checkups/loading-twotone-loop.svg') ,
                                                          )
                            :SvgPicture.asset('assets/images/icons/medical_checkups/ai-sparkle-20-bold.svg'),
                            const SizedBox(width: 12,),
                            Text(state.explaining?'جاري إعداد الشرح': 'اشرح لي نتيجة الفحص',style: TextStyle(color: Color(0xffffffff),fontSize: 16,fontWeight: FontWeight.w600),)],
                        ),
                      ),
                    ) ,
                  )
                  
              
                  
                ],
              ),),
          ),);}
          else if (state is Examloading||state is Examinial)
                 { return const Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
                  else if(state is ExamError)
                  {
                    return Center(
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 40),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(state.type==Examerror.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==Examerror.noInternet?'لا يوجد اتصال بالإنترنت':state.type==Examerror.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',style: const TextStyle(color: Color(0xff2B6CB0)),),
                          TextButton(onPressed: (){
                            state.type==Examerror.unauthorized?unauthorized():context.read<Examcubit>().load( fileId: widget.fileId);
                          }, child: Text(state.type==Examerror.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',textAlign: TextAlign.center,style: TextStyle(color: Color(0xff475569)),))
                      
                        ],
                      ),
                    ),
                                  );}
                  return SizedBox.shrink();},
        ),
      )));
  }
}