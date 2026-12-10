import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/svg.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cibitstateonerequst/state.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/cubit.dart';
import 'package:mobile/accesspermissions/widgets/Determiningvalidityperiod.dart';
import 'package:mobile/accesspermissions/widgets/accessrequestdetails_card.dart';
import 'package:mobile/accesspermissions/widgets/accessrequestdetails_headder.dart';
import 'package:mobile/accesspermissions/widgets/approved_validity_period_card.dart';
import 'package:mobile/buttonsheet.dart';
import 'package:mobile/accesspermissions/widgets/rejectUndoBanner.dart';
import 'package:mobile/accesspermissions/widgets/textfeild.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/button.dart';
import 'package:mobile/functionstimedate.dart';
import 'package:mobile/navigationbar.dart';

class AccessrequestdetailsScreen extends StatefulWidget {
  final int accessRequestId;
  final String status;
  const AccessrequestdetailsScreen({super.key, required this.accessRequestId,  this.status='All'});

  @override
  State<AccessrequestdetailsScreen> createState() => _AccessrequestdetailsScreenState();
}

class _AccessrequestdetailsScreenState extends State<AccessrequestdetailsScreen> {
  bool _busy=false;
   String _actionmassege(Actionaccess Action){
              switch (Action){
                
                case Actionaccess.conflict:return 'تغيرت حالة الطلب  تم تحديث الصفحه';
                case Actionaccess.expired:return 'انتهت مهلة هذا الطلب';
                case Actionaccess.baddata :return 'البيانات ناقصه أو غير صحيحة';
                case Actionaccess.noInternet:return 'تحقق من الاتصال بالانترنت';
                case Actionaccess.wrongpolicy :return 'ليس لديك صلاحية لهذا الإجراء';
                case Actionaccess.unauthorized:return  'انتهت الجلسة، سجلي الدخول من جديد';
                default :return 'حدث خطأ حاول مرة أخرى';
              }} 
 void _showmassege(Actionaccess action){
  ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(_actionmassege(action),style: TextStyle(color: const Color(0xff475569)),textAlign: TextAlign.center,)));
 }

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
    if(_action==Actionaccess.conflict||_action==Actionaccess.expired){
      context.read<OneAccessRequestCubit>().oneAccessRequest(accessRequestId: widget.accessRequestId);
    }
    _showmassege(_action);
  }
 }
  
  int?  selectionindex;
  GlobalKey<FormState> globalKey=GlobalKey<FormState>();
  final  TextEditingController controller=TextEditingController();
  bool fieldnotempty=false;
  bool isSubmitted=false;
  bool isregected=false;
  bool isaccepted=false;
  bool isExtending=false;
  bool isExtended=false;
  bool isRevoked=false;
  bool isRevoking=false;
  bool showbanner= false;
  DateTime start=DateTime.now();
 

   Timer? timer;
  int seconds=0;
  String? numberofdays;
  
    @override
  void dispose() {
    // TODO: implement dispose
    controller.dispose();
    timer?.cancel();
    super.dispose();
  }
  void _start_timer(int secs){
    timer?.cancel();
     setState(() {
       seconds=secs;
     });
     timer=Timer.periodic(const Duration(seconds: 1), (t){
      
      {setState(() {
        seconds--;
        if(seconds<=0){
        
         t.cancel();
         if(mounted) {
           context.read<OneAccessRequestCubit>().oneAccessRequest(accessRequestId: widget.accessRequestId);
         }
        }
      });}
        
       
      });
  }
  void rejectUndo(){
          
    _run(()=>context.read<OneAccessRequestCubit>().undorequist(accessRequestId: widget.accessRequestId),
     (){timer?.cancel();
        setState(() {
                  isregected=false;
                  isRevoked=false;
                  isRevoking=false;
                  showbanner=false;
              }); });
  }
  
 late Accesspermissionscubit _listCubit;
  @override
  void initState() {
    // TODO: implement initState
    super.initState();
     _listCubit = context.read<Accesspermissionscubit>();
    context.read<OneAccessRequestCubit>().oneAccessRequest(accessRequestId: widget.accessRequestId);
  }
 
  @override
  Widget build(BuildContext context) {
    
    return  PopScope(
      canPop: Navigator.canPop(context),
      onPopInvokedWithResult: (didPop, result) {
         debugPrint('POP didPop=$didPop tab=${widget.status}');
        _listCubit.load(widget.status);
        if(!didPop){
          Navigator.pushAndRemoveUntil(context,MaterialPageRoute(builder: (_)=> Navigationbar()), (route)=>false);
        }
      },
      child: SafeArea(
        child: Scaffold(
          body:BlocListener<OneAccessRequestCubit,OneAccessRequestsState>(
            listener: (BuildContext context, state) { 
               if(state is OneAccessRequestLoded &&state.item.canUndoRejection&&state.item.rejectionUndoUntil!=null){
            seconds= state.item.rejectionUndoUntil!.difference(DateTime.now()).inSeconds.clamp(0, 90).toInt() ;
            if(seconds>0){
              setState(() {
                showbanner=true;
                isregected=true;
              });
              _start_timer(seconds);
            }
              
            }
             },
            child: BlocBuilder<OneAccessRequestCubit,OneAccessRequestsState>(
              builder: (BuildContext context, state) {
                
                
               final cubit=context.read<OneAccessRequestCubit>();
                  
                if(state is OneAccessRequestLoded)
               
               
               {
                final i = state.item;
                  debugPrint('''
status: ${i.status}
                  doctorname: ${i.doctorname}
                  validityType: ${i.validityType}
                  sentAt: ${i.sentAt}
                  accessExpiresAt: ${i.accessExpiresAt}
                  closedAt: ${i.closedAt}
                  rejectionUndoUntil: ${i.rejectionUndoUntil}
                  canAccept: ${i.canAccept}
                  canReject: ${i.canReject}
                  canExtend: ${i.canExtend}
                  canClose: ${i.canClose}
                  canUndoRejection: ${i.canUndoRejection}
                  ''');
                
                final item=state.item;
                
                 
                bool isactive=item.status=='Active';
               // bool ispending=(item.status=='Pending'&&!item.canUndoRejection);
                bool isRejected=(item.status=='Rejected')||(item.status=='Pending'&&item.canUndoRejection);
                bool isexpierd=item.status=='RequestExpired';
                bool isclosed=item.status=='Closed'||item.status=='AccessExpired';
                 DateTime? end=item.status=='Closed'?item.closedAt??item.accessExpiresAt:item.accessExpiresAt ;
                
                return
               
               LayoutBuilder(
                builder: (BuildContext context, BoxConstraints constraints) { 
                  return RefreshIndicator(
                    onRefresh: ()async {await context.read<OneAccessRequestCubit>().oneAccessRequest(accessRequestId: widget.accessRequestId);},
                    child: SingleChildScrollView(
                      physics: const AlwaysScrollableScrollPhysics(),
                    child:ConstrainedBox(constraints: BoxConstraints(
                      minHeight: constraints.maxHeight
                    ),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Column(
                      children: [
                        AccessrequestdetailsHeadder(status: widget.status,isexpired:isclosed,isregected:isRejected||isexpierd||isregected ,isaccepted:isactive),
                        Padding(
                          padding: EdgeInsets.all(24),
                          child: Column(
                           
                            children: [
                              if((!isExtending&&showbanner)||isexpierd)
                              Padding(
                                padding:EdgeInsets.only(bottom: 20),
                                child: AnimatedSwitcher(duration: const Duration(milliseconds: 300),
                                switchInCurve: Curves.easeOut,
                                switchOutCurve: Curves.easeOut,
                                transitionBuilder: (child, animation) => FadeTransition(opacity: animation,child: child,),
                                child:seconds>0 &&  (isRevoking||isregected)?Rejectundobanner(namedoctor: state.item.doctorname,rejectUndo:rejectUndo ,seconds: seconds,isRevoking:isRevoking)
                                :
                                
                                Container(
                                  width: double.infinity,
                                  padding:const EdgeInsets.symmetric(vertical: 8,horizontal: 12),
                                  decoration: BoxDecoration(color: Color(isaccepted||isExtended||isregected||isRevoked?0xffECFDF5 :0xffFFFBEB),borderRadius: BorderRadius.circular(12),border: Border.all(color: Color(isaccepted||isExtended||isregected||isRevoked?0xff10B981 :0xffF59E0B)),),
                                  child:Row(
                                    children: [
                                      SvgPicture.asset('assets/images/icons/accesspermissions/pageaccessrequestdetails/Frame ${isaccepted||isExtended||isregected||isRevoked?2:1}.svg'),
                                      const SizedBox(width: 8,),
                                      Expanded(child: Text(isregected?'تم رفض الطلب بنجاح': isaccepted&&!isExtended ?'تم قبول طلب د. ${item.doctorname} بنجاح.':isexpierd?'انتهت صلاحية الطلب. تواصل مع الطبيب لإرسال طلب جديد' :isExtended?'تم تمديد مدة الصلاحية بنجاح.':isRevoked?'تم الغاء الوصول بنجاح':'هذا الطلب  ينتهي خلال ${Functionstimedate.remaningtext((item.accessExpiresAt??item.sentAt.add(const Duration(hours: 48))).difference(DateTime.now()))} من الآن!',style: TextStyle(color: Color(isaccepted||isExtended||isregected||isRevoked?0xff0B192C: 0xff475569)),))],
                                  ) ,)),
                              )
                              ,
                                
                                AccessrequestdetailsCard(doctorname: 'د. ${item.doctorname}', specialty: item.doctorspecialization, workplace: item.workplacename, accessType: 'حالة عادية', requestDate: Functionstimedate.datetostring(item.sentAt),),
                                const SizedBox(height: 24,),
                                if(isclosed||isactive)
                                ApprovedValidityPeriodCard(
                                  typeperiod:item.validityType=='TreatmentDuration' ? 'لمدة العلاج فقط':item.validityType=='Permanent' ?'وصول دائم':'لمدة مخصصة',
                                 start: 'بدأ في ${Functionstimedate.datetostring(item.accessStartedAt??item.sentAt)}',
                                 end: end==null?null: '${isclosed?'انتهى':'ينتهي'}  في ${Functionstimedate.datetostring(end)}'),
                                if(!(isactive||isclosed))
                                Determiningvalidityperiod(isregected:isRejected||isexpierd,isSubmitted: isSubmitted,selectionindex: selectionindex,globalKey: globalKey,onChanged: (String value){
                                 setState(() {
                                   fieldnotempty=value.trim().isNotEmpty;
                                 });
                                },
                                 ontap: (int value){
                                  setState(() {
                                  selectionindex=value;
                                });}, controller: controller,),
                                SizedBox(height:isExtending?16:  32,),
                                if(isExtending)
                                  Column(
                                  crossAxisAlignment: CrossAxisAlignment.stretch,
                                  children:  [
                                    Text('عدد الأيام الراغب بتمديدها',style: TextStyle(color: Color(0xff0B192C)),),
                                    SizedBox(height: 8,),
                                    Form(
                                    key: globalKey,
                                    child:  Textfeild(controller: controller, isSubmitted: isSubmitted, onChanged:  (String value){
                                      setState(() {
                                        fieldnotempty=value.trim().isNotEmpty;
                                      });
                                      },validator:  (value){
                                        if(value==null || value.trim().isEmpty) {
                                          return 'يرجى إدخال مدة الصلاحية';
                                        }else{
                                        final v=int.parse(value);
                                        if(v<=0 ) {
                                          return 'يرجى إدخال عدد أيام صحيح أكبر من 0';
                                        }
                                        else if(v>90){
                                          return 'الحد الأقصى لمدة الصلاحية هو 90 يوماً';
                                        }
                                      }
                                      return null;
                                      },))
                                    
                                  ],
                                ),
                                if(item.canAccept||item.canReject)
                                Row(
                                  children: [
                                    if(item.canAccept)
                                    Expanded(child: Buttonn(width: double.infinity, text: 'قبول الطلب',isgreen: true, onPressed: () { 
                                      setState(() {
                                        isSubmitted=true;
                                      });
                                      if(selectionindex!=2||selectionindex==2&& globalKey.currentState!.validate()){
                                       _run(
                                        ()=>cubit.acceptrequist(accessRequestId: item.requestId, durationType: selectionindex==0?'TreatmentDuration':selectionindex==1?'Permanent':'Custom',
                                        customEndDate:selectionindex==2? DateTime.now().add(Duration(days:int.parse(controller.text.trim()) )):null),
                                        (){ setState(() {
                                          showbanner=true;
                                          isaccepted=true;
                                          });});
                                      }
                                     },canpressed: selectionindex!=null&&(selectionindex==2? fieldnotempty:true))),
                                     
                                    SizedBox(width:item.canReject? 16:0,),
                                    if(item.canReject)
                                    Expanded(child: Buttonn(width: double.infinity, text: 'رفض الطلب',
                                     onPressed: () async{
                                     final res=await buttonsheet(context,namedoctor: item.doctorname,isaccepted: isactive);
                                     if(res??false){
                                        
                                        _run(()=>cubit.rejectrequist(accessRequestId: item.requestId),
                                         (){
                                          final stl=cubit.state;
                                          final until=  stl is OneAccessRequestLoded?stl.item.rejectionUndoUntil:null;
                                          final sec=until==null?0:until.difference(DateTime.now()).inSeconds.clamp(0, 90).toInt();
                                          
                                          setState(() {
                                           showbanner=true; selectionindex=null;isregected=true;
                                         }); _start_timer(sec);});
                                        }},backcolor: false,isregectedbottun: true,))
                                  ],
                                ),
                                
                              
                              
                              
                                
                            ],
                          ),
                        )
                              
                      ],
                    ),
                    if(item.canExtend||item.canClose)
                    Padding(
                      padding: const EdgeInsets.all(24),
                      child: Column(
                                  
                                  children: [
                                    if(item.canExtend)
                                    Buttonn(width: double.infinity, text:isExtending?'حفظ التحديثات' :'تمديد مدة الصلاحية',isgreen: true, onPressed: () { 
                                    if(isExtending){
                                      setState(() {
                                        isSubmitted=true;
                                      });
                                      if(globalKey.currentState!.validate()){
                                        _run(()=>cubit.extendrequist(accessRequestId: item.requestId, newEndDate: (item.accessExpiresAt??DateTime.now()).add(Duration(days:int.parse(controller.text.trim()) ))), 
                                        (){
                                         setState(() {
                                          showbanner=true;
                                          isaccepted=true;
                                          isExtending=false;
                                          selectionindex=2;
                                          isExtended=true;
                                        });
                                        });
                                        
                                      }
                    
                                    }else{
                                      setState(() {
                                      isExtending=true; isSubmitted=false; controller.clear();
                                    });
                                    } }),
                                     SizedBox(height:item.canClose? 16:0,),
                                    if(item.canClose)
                                    Buttonn(width: double.infinity, text: 'إغلاق الوصول', onPressed: () async{
                                     final res=await buttonsheet(context,namedoctor:  item.doctorname,isaccepted:isactive);
                                     
                                     if(res??false){
                                      _run(()=>cubit.closerequist(accessRequestId: item.requestId),
                                       (){
                                        setState(() {
                                           showbanner=true;
                                           isRevoked=true;selectionindex=null;
                                            isExtending=false;
                                            isaccepted=false;
                                            isSubmitted=false;
                                            isExtended=false;
                                                                     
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
                 },
                
              );}
              else if (state is OneAccesspermissionsloading||state is OneAccesspermissionsinial)
                 { return const Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
                  else if(state is OneAccessRequestsError)
                  {
                    return Center(
                    child: Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 40),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(state.type==AccessError.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==AccessError.noInternet?'لا يوجد اتصال بالإنترنت':state.type==AccessError.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',textAlign: TextAlign.center,style: const TextStyle(color: Color(0xff2B6CB0)),),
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
                              
                            } ),(route)=>false ):context.read<OneAccessRequestCubit>().oneAccessRequest(accessRequestId: widget.accessRequestId);
                          }, child: Text(state.type==AccessError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',style: TextStyle(color: Color(0xff475569)),))
                      
                        ],
                      ),
                    ),
                                  );}
                  return SizedBox.shrink();
              },
              
            ),
          ) ,
          
                        
        ),
      ),
    );
  }
}