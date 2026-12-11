import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstateemergency/states.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/cubit.dart';
import 'package:mobile/accesspermissions/widgets/accessrequestdetails_card.dart';
import 'package:mobile/accesspermissions/widgets/accessrequestdetails_headder.dart';
import 'package:mobile/buttonsheet.dart';
import 'package:mobile/accesspermissions/widgets/rejectUndoBanner.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/button.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/navigationbar.dart';

class Emergencyrequistdetails extends StatefulWidget {
   final int accessRequestId;
   final String status;
  const Emergencyrequistdetails({super.key, required this.accessRequestId,  this.status='All'});

  @override
  State<Emergencyrequistdetails> createState() => _EmergencyrequistdetailsState();
}

class _EmergencyrequistdetailsState extends State<Emergencyrequistdetails> {
  int seconds=0;
  bool _busy=false;
  String _actionmassege(Actionaccess Action){
              switch (Action){
                
                case Actionaccess.conflict:return 'تغيرت حالة الطلب  تم تحديث الصفحه';
                case Actionaccess.tooManyRequests:return 'محاولات كتيرة، حاول بعد قليل';
                case Actionaccess.noInternet:return 'تحقق من الاتصال بالانترنت';
                case Actionaccess.wrongpolicy :return 'ليس لديك صلاحية لهذا الإجراء';
                case Actionaccess.unauthorized:return  'انتهت الجلسة، سجلي الدخول من جديد';
                default :return 'حدث خطأ حاول مرة أخرى';
              }} 
 void _showmassege(Actionaccess action){
  ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(_actionmassege(action),style: const TextStyle(color: Color(0xff475569)),textAlign: TextAlign.center,)));
 }
bool showbanner=false;
 Future<void> _run( Future<Actionaccess> Function() action,VoidCallback onsuccess)async{
    if(_busy)return;
  setState(() {
    _busy=true;
  });
  final _action =await action();
  if(!mounted)return;
  setState(() {
    _busy=false;
  });
  
  if(_action==Actionaccess.success) {
    onsuccess();
  } else {
    if(!mounted)return;
    if(_action==Actionaccess.conflict){
      context.read<Emergencycubit>().emergencyoneAccessRequest(accessRequestId: widget.accessRequestId);
    }
    _showmassege(_action);
  }
 }
 
  Timer? timer;
 
  void _start_timer(int secs){
    timer?.cancel();
     seconds=secs;
    setState(() {
     seconds =secs;
    });
     timer=Timer.periodic(const Duration(seconds: 1), (t){
      {setState(() {
        seconds--;});
        if(seconds<=0){
         
          if(mounted) {
            context.read<Emergencycubit>().emergencyoneAccessRequest(accessRequestId: widget.accessRequestId);
          }
        t.cancel();
         
        }
      }
      });
  }
  void rejectUndo(){
    _run(()=>context.read<Emergencycubit>().undodenyrequist(emergencyRequestId: widget.accessRequestId), (){
       timer?.cancel();
    });
  }
  late Accesspermissionscubit _listCubit;
  @override
  void initState() {
    // TODO: implement initState
    super.initState();
    _listCubit=context.read<Accesspermissionscubit>();
    context.read<Emergencycubit>().emergencyoneAccessRequest(accessRequestId: widget.accessRequestId);
  }
  @override
  void dispose() {
    timer?.cancel();
    super.dispose();
  }
  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: Navigator.canPop(context),
      onPopInvokedWithResult: (didPop, result) {
        _listCubit.load(widget.status);
        if(!didPop){
          Navigator.pushAndRemoveUntil(context,MaterialPageRoute(builder: (_)=> Navigationbar()), (route)=>false);
        }
      },
      child: SafeArea(child: Scaffold(
        body: BlocListener<Emergencycubit,EmergencyState>(
          listener: (BuildContext context, state) { 
            if(state is EmergencyLoded &&state.item.canUndo&&state.item.undoDeadline!=null){
            seconds= state.item.undoDeadline!.difference(DateTime.now()).inSeconds.clamp(0, 90).toInt() ;
            if(seconds>0){
              setState(() {
                showbanner=true;
              });
              _start_timer(seconds);
            }
              
            }
           },
          child: BlocBuilder<Emergencycubit,EmergencyState>(
                
            builder: (BuildContext context,  state) {
             final cubit=context.read<Emergencycubit>();
              if(state is EmergencyLoded)
             { 
              final i = state.item;
                debugPrint('''
requestId: ${i.requestId}
                doctorName: ${i.doctorName}
                doctorSpecialization: ${i.doctorSpecialization}
                workplaceName: ${i.workplaceName}
                confirmationStatus: ${i.confirmationStatus}
                response: ${i.response}
                canRespond: ${i.canRespond}
                canUndo: ${i.canUndo}
                declaredAt: ${i.declaredAt}
                responseDeadline: ${i.responseDeadline}
                undoDeadline: ${i.undoDeadline}
                serverTime: ${i.serverTime}
                ''');
              final item=state.item;
               bool isPending=item.confirmationStatus=='Pending'&&item.response==null;
              bool isregected=item.response=='Denied'&&(item.confirmationStatus=='Pending'||item.confirmationStatus=='Reported');
              bool isaccepted=item.confirmationStatus=='Confirmed';
              bool isexpierd=item.confirmationStatus=='NoResponse'||(item.confirmationStatus=='Reported'&&item.response==null);
               return LayoutBuilder(builder:(context, constraints) {
              return RefreshIndicator(
                onRefresh: () => cubit.emergencyoneAccessRequest(accessRequestId: widget.accessRequestId),
                child: SingleChildScrollView(
                  physics: const AlwaysScrollableScrollPhysics(),
                  child: ConstrainedBox(
                    constraints:BoxConstraints(minHeight: constraints.maxHeight)
                    ,child: Column(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Column(
                         children: [
                           AccessrequestdetailsHeadder(status: widget.status,isexpired:isexpierd,isregected:false ,isaccepted:true),
                           Padding(padding:const EdgeInsets.all(24),
                           child:Column(
                            children: [
                              (isPending||item.confirmationStatus=='NoResponse'||isaccepted||isregected||item.canUndo)&&showbanner?
                              Padding(
                                padding: const EdgeInsets.only(bottom: 20),
                
                                child: AnimatedSwitcher(
                                transitionBuilder: (child, animation) => FadeTransition(opacity: animation,child: child,),duration: const Duration(microseconds: 300),switchInCurve: Curves.easeOut,switchOutCurve: Curves.easeOut,
                                child: (item.canUndo)?Rejectundobanner(namedoctor: state.item.doctorName,rejectUndo:rejectUndo ,seconds:item.undoDeadline!.difference(DateTime.now()).inSeconds.clamp(0, 90).toInt() ,isemergency:true):
                                
                                Container(
                                    width: double.infinity,
                                    padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 12),
                                    decoration: BoxDecoration(
                                      borderRadius: BorderRadius.circular(12),
                                    
                                      color: Color(isregected||isaccepted?0xffECFDF5 :isexpierd?0xffFFFBEB :0xffFEF2F2),border: Border.all(color: Color(isregected||isaccepted?0xff10B981:isexpierd?0xffF59E0B :0xffEF4444))),
                                    child:Row(
                                      children: [
                                        SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/Frame ${isregected||isaccepted?2:isexpierd?1: 3}.svg'),
                                        const SizedBox(width: 8,),
                                        
                                        Expanded(child: Text(isexpierd?'انتهت مهلة الرد على هذا الدخول.': isaccepted?'تم تسجيل تأكيدك وعلمك بالدخول.':isregected?'تم إرسال بلاغك عن الوصول الطارئ للإدارة للمراجعة الفورية.':'حدث دخول طارئ لسجلك الطبي، وبانتظار توثيقك له!',style: TextStyle(color: Color(isregected||isaccepted?0xff0B192C :isexpierd?0xff475569 :0xffB91C1C)),),)
                                        ],
                                    ) ,),),
                              ):SizedBox.shrink(),
                              AccessrequestdetailsCard(doctorname: 'د. ${item.doctorName}', specialty: item.doctorSpecialization, workplace: item.workplaceName, accessType: 'حالة طارئة',isemergency: true, requestDate:Functionstimedate.datetostring(item.declaredAt) ,ExpirationDate: Functionstimedate.datetostring(item.responseDeadline),),
                              Padding(padding: const EdgeInsets.only(top: 16),
                              child: Row(
                                children: [
                                  SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/bx_error-circle.svg'),
                                  const SizedBox(width: 8,),
                                  const Expanded(child: Text( 'هذا إعلام لاحق، ردك بالقبول أو النفي لن يقطع حالة الوصول المباشرة.',style: TextStyle(color: Color(0xff475569),fontSize: 12),))
                                ],
                              ),)
                
                
                            ],
                           ) ,),
                           
                         ], 
                        
                        ),
                        if(item.canRespond)
                         Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                                  
                                  children: [
                                    
                                    Buttonn(width: double.infinity, text:'أؤكد علمي بالدخول',isgreen: true, onPressed: 
                                    () {  
                                      _run(()=>cubit.confirmrequist(emergencyRequestId: item.requestId), (){setState(() {
                                        showbanner=true;
                                      });});
                                    
                                   }),
                                    const SizedBox(height: 16,),
                                    Buttonn(width: double.infinity, text: 'لا أعلم بهذا الدخول', onPressed: () async{
                                     final res=await buttonsheet(context,isemergency:true, namedoctor: '');
                                     if(res??false){
                                      _run(()=>cubit.denyrequist(emergencyRequestId: item.requestId), 
                                      (){
                                        final stl=cubit.state;
                                        final until=stl is EmergencyLoded? stl.item.undoDeadline:null;
                                        final sec=until==null?0:until.difference(DateTime.now()).inSeconds.clamp(0, 90).toInt();
                                        _start_timer(sec);
                                        setState(() {
                                          showbanner=true;
                                        });
                                      });
                                     
                                     }
                                      },backcolor: false,isregectedbottun: true,)
                                  ],
                                ),
                    ),
                      ],
                    ),),
                ),
              );
            },);} else if (state is Emergencyloading||state is Emergencyinial)
                 { return const Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
                  else if(state is EmergencysError)
                  {
                    return Center(
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 40),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(state.type==AccessError.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==AccessError.noInternet?'لا يوجد اتصال بالإنترنت':state.type==AccessError.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',style: const TextStyle(color: Color(0xff2B6CB0)),),
                          TextButton(onPressed: (){
                            state.type==AccessError.unauthorized?Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
                                 transitionDuration: const Duration(milliseconds: 300),
                            reverseTransitionDuration: const Duration(milliseconds: 300),
                            transitionsBuilder: (context, animation, secondaryAnimation, child) {
                              return FadeTransition(
                                opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                                child: child,);
                                
                            },
                            pageBuilder:(_, animation, animationn){
                              return const AuthTypeScreen();
                              
                            } ),(route)=>false ):context.read<Emergencycubit>().emergencyoneAccessRequest(accessRequestId: widget.accessRequestId);
                          }, child: Text(state.type==AccessError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',textAlign: TextAlign.center,style: TextStyle(color: Color(0xff475569)),))
                      
                        ],
                      ),
                    ),
                                  );}
                  return SizedBox.shrink();
             },
             
          ),
        ),
      )),
    );
  }
}