
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/buttonsheet.dart';
import 'package:mobile/button.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitioncubit.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestcubit.dart';
import 'package:mobile/medical_checkups/cubitstates/verticationpage/verticationpagecubit.dart';
import 'package:mobile/medical_checkups/cubitstates/verticationpage/verticationpagestates.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/examination_details_header.dart';
import 'package:mobile/medical_checkups/widgets/incomingeximanitiondetails/examinationfile_card.dart';
import 'package:mobile/medical_checkups/widgets/examinationdetails/exmanationdetails_card.dart';
import 'package:mobile/navigationbar.dart';

class Verticationpage extends StatefulWidget {
  final int fileId;
  final int submissionId;
  
  const Verticationpage({super.key, required this.fileId, required this.submissionId});

  @override
  State<Verticationpage> createState() => _VerticationpageState();
}

class _VerticationpageState extends State<Verticationpage> {
  bool _busy=false;
  void _refresh(){
    context.read<Incomingeximanitioncubit>().load(type: 'both');
     context.read<Mytestscubit>().load(type: 'both');
  }
   String _actionmassege(ActionVertication Action){
              switch (Action){
                
                case ActionVertication.conflict:return 'تغيرت حالة الطلب  تم تحديث الصفحه';
                case ActionVertication.Expired:return 'انتهت مهلة التحقق، ولم تتم إضافة الملف إلى سجلك';
                case ActionVertication.noInternet:return 'تحقق من الاتصال بالانترنت';
                case ActionVertication.wrongpolicy :return 'ليس لديك صلاحية لهذا الإجراء';
                case ActionVertication.unauthorized:return  'انتهت الجلسة، سجلي الدخول من جديد';
                default :return 'حدث خطأ حاول مرة أخرى';
              }} 
 void _showmassege(ActionVertication action){
  ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(_actionmassege(action),style: const TextStyle(color: Color(0xff475569)),textAlign: TextAlign.center,)));
 }
  Future<void> _run( Future<ActionVertication> Function() action,VoidCallback onsuccess)async{
  if(_busy)return;
  setState(() {
    _busy=true;
  });
  final _action =await action();
  if(!mounted)return;
  setState(() {
    _busy=false;
  });
  if(_action==ActionVertication.success) {
    onsuccess();
  } else {
    if(!mounted)return;
    if(_action==ActionVertication.conflict||_action==ActionVertication.Expired){
      context.read<Verticationpagecubit>().load(submissionId: widget.submissionId, fileId: widget.fileId);
      _refresh();
    }
    _showmassege(_action);
  }
 }
  
  bool isaccepted=false;
 
  
  @override
  void initState() {
    // TODO: implement initState
    super.initState();
    context.read<Verticationpagecubit>().load(submissionId: widget.submissionId, fileId: widget.fileId);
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
        body: BlocBuilder<Verticationpagecubit,Verticationstates>(
          builder: (BuildContext context, state) { 
          if (state is VerticationLoded)
         {
          final item=state.item;
          final file=state.file;
          final accepted=isaccepted||file.status=='Verified';
          final expierd=file.status=='Expired'||item.verificationExpired;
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
                      ExaminationDetailsHeader(isaccepted: accepted,isexpired:expierd ,  pagename: 'التحقق من ملف الفحص',),
                      Padding(padding:EdgeInsets.all(24),
                  child: Column(
                    children: [
                      
                      Padding(
                        padding: const EdgeInsets.only(bottom: 20),
                        child: AnimatedContainer(
                                            width: double.infinity,
                                            padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 12),
                                            decoration: BoxDecoration(
                                              borderRadius: BorderRadius.circular(12),
                                            
                                              color: Color(accepted?0xffECFDF5 :0xffFFFBEB ),border: Border.all(color: Color(accepted?0xff10B981:0xffF59E0B ))),
                                            duration: const Duration(milliseconds: 300),
                                            child:Row(
                                              children: [
                                                SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/Frame ${accepted?2:1}.svg'),
                                                const SizedBox(width: 8,),
                                                
                                                Expanded(child: Text(expierd?'انتهت مدة التحقق ولم يضاف الملف الى سجلك.': accepted?'تمت إضافة الملف إلى سجل فحوصاتك، ويمكنك فتحه وتحميله الآن.':file.status=='NotAccepted'?'تم تحديد أن هذا الفحص لا يخصك.':'تنتهي مهلة قبولك الملف بعد ${Functionstimedate.remaningtext(item.verificationDeadlineUtc.difference(DateTime.now()))}.',style: TextStyle(color: Color(accepted?0xff0B192C :0xff475569 )),),)
                                                ],
                                            ) ,),
                      ),
                      ExmanationdetailsCard(type: item.type=="Laboratory"?'تحاليل':"أشعة",centerName:item.centerName, examinationname:file.examName,  doctorname: item.doctorName,linkedOrderId:item.linkedOrderId, examinationdate: file.procedureDate),
                      const SizedBox(height: 20,),
                      ExaminationfileCard(filename: file.filename??'${file.examName}_${file.procedureDate.toIso8601String().substring(0,10)}_${item.centerName}.pdf',notresponce:!accepted)
                    ],
                  ),),
          
                    ],
                  ),
                  if(!(expierd))
                  Padding(
                        padding: const EdgeInsets.all(24),
                        child: Column(
                                    
                                    children: [
                                      if(file.canAccept||accepted)
                                      Buttonn(width: double.infinity, text:accepted?'فتح سجل فحوصاتي':'الفحص يخصني',isgreen: true, onPressed: 
                                      () {  
                                      if(!accepted)
                                      { _run(()=>context.read<Verticationpagecubit>().accept(fileId: file.fileId), (){
                                        setState(() {
                                        isaccepted=true;
                                      }); _refresh();});
                                      
                                      }else{
                                        _refresh();
                                        Navigator.pushAndRemoveUntil(context, MaterialPageRoute(builder: (_)=> Navigationbar(currentindex: 2,)),(route)=>false);
                                       }
                                      
                                     }),
                                     if((!accepted)&&file.canReject)
                                      const SizedBox(height: 16,),
                                      if((!accepted)&&file.canReject)
                                      Buttonn(width: double.infinity, text: 'الفحص لا يخصني', onPressed: () async{
                                       final res=await buttonsheet(context, namedoctor: item.doctorName??"",examination:true);
                                       if(mounted)
                                       {if(res??false){
                                        _run(()=>context.read<Verticationpagecubit>().reject(fileId: file.fileId), ()async{
                                           _refresh();

                                          if(mounted) Navigator.pop(context);
                                        });
                                       
          
                                       }}
                                        },backcolor: false,isregectedbottun: true,)
                                    ],
                                  ),
                      )
                  
                ],
              ),),
          ),);}
          else if (state is Verticationloading||state is Verticationinial)
                 { return const Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
                  else if(state is VerticationError)
                  {
                    return Center(
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 40),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(state.type==VertError.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==VertError.noInternet?'لا يوجد اتصال بالإنترنت':state.type==VertError.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',style: const TextStyle(color: Color(0xff2B6CB0)),),
                          TextButton(onPressed: (){
                            state.type==VertError.unauthorized?Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
                                 transitionDuration: const Duration(milliseconds: 300),
                            reverseTransitionDuration: const Duration(milliseconds: 300),
                            transitionsBuilder: (context, animation, secondaryAnimation, child) {
                              return FadeTransition(
                                opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                child: child,);
                                
                            },
                            pageBuilder:(_, animation, animationn){
                              return const AuthTypeScreen();
                              
                            } ),(route)=>false ):context.read<Verticationpagecubit>().load(submissionId: widget.submissionId, fileId: widget.fileId);
                          }, child: Text(state.type==VertError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',textAlign: TextAlign.center,style: TextStyle(color: Color(0xff475569)),))
                      
                        ],
                      ),
                    ),
                                  );}
                  return SizedBox.shrink();
          },
        ),
      )));
  }
}