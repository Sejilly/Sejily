import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitioncubit.dart';
import 'package:mobile/medical_checkups/cubitstates/incomingexamination/incomingeximanitionstates.dart';
import 'package:mobile/medical_checkups/widgets/Incoming_examination_card.dart';
import 'package:mobile/medical_checkups/widgets/emptycard.dart';

class Incomingexamination extends StatefulWidget {
  final bool isnotification;
  final int?submissionId;
 
  final Future<void> Function()  load;
   Incomingexamination({this.isnotification=false,this.submissionId,super.key, required this.load});

  @override
  State<Incomingexamination> createState() => _IncomingexaminationState();
}

class _IncomingexaminationState extends State<Incomingexamination> {
  Map<int,GlobalKey>_keys={};
  bool _isscroll=false;
  void _scrolletarget(){
  if(_isscroll||!widget.isnotification||widget.submissionId==null)return;
  final cxt=_keys[widget.submissionId]?.currentContext;
  if(cxt==null)return;
  _isscroll=true;
  Scrollable.ensureVisible(
    cxt,
    curve: Curves.easeOut,
    duration: Duration(milliseconds: 300),
    alignment: 0
  );
}
  @override
  Widget build(BuildContext context) {
    return RefreshIndicator(
      onRefresh: ()=>widget.load(),
      child: BlocBuilder<Incomingeximanitioncubit,Incomingeximanitionstates>(builder: (context,state){
        if(state is IncomingeximanitionLoded ){
           if(state.item.isEmpty)
          {return LayoutBuilder(builder:(context, constraints) =>
           SingleChildScrollView(physics: const AlwaysScrollableScrollPhysics(),
           child: ConstrainedBox(constraints: BoxConstraints(minHeight: constraints.maxHeight),
           child: const Expanded(child: Emptycard( title: 'لا توجد ملفات جديدة للمراجعة', description: 'عند إرسال تحليل أو أشعة جديدة من أي مركز طبي، ستصلك هنا لتأكيد أنها تخصك قبل إضافتها لسجلك.',)),),),);}
          WidgetsBinding.instance.addPostFrameCallback((timeStamp) =>_scrolletarget() ,);
          bool hastarget=widget.isnotification&&state.item.any((e)=>e.submissionId==widget.submissionId);
          return ListView(
            physics:  AlwaysScrollableScrollPhysics(),
            children: [
              for(int i=0; i<state.item.length;i++)
              IncomingExaminationCard(
             
              key:_keys.putIfAbsent(state.item[i].submissionId, ()=>GlobalKey()) ,
              isexpanded:hastarget?widget.submissionId==state.item[i].submissionId:i==0 ,
              item: state.item[i],)
            ],
          );
        } else if (state is Incomingeximanitionloading||state is Incomingeximanitioninial)
             { return  Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
              else if(state is IncomingeximanitionError)
              {return Center(
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 40),
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Text(state.type==IncomingError.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==IncomingError.noInternet?'لا يوجد اتصال بالإنترنت':state.type==IncomingError.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',textAlign: TextAlign.center,style: const TextStyle(color: Color(0xff2B6CB0)),),
                      TextButton(onPressed: (){
                        state.type==IncomingError.unauthorized?Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
                             transitionDuration: const Duration(milliseconds: 300),
                        reverseTransitionDuration: const Duration(milliseconds: 300),
                        transitionsBuilder: (context, animation, secondaryAnimation, child) {
                          return FadeTransition(
                            opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                            child: child,);
                            
                        },
                        pageBuilder:(_, animation, animationn){
                          return const AuthTypeScreen();
                          
                        } ),(route)=>false ):widget.load();
                      }, child: Text(state.type==IncomingError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',style: TextStyle(color: Color(0xff475569)),))
                  
                    ],
                  ),
                ),
              );}return SizedBox.shrink();
      }), );
  }
}