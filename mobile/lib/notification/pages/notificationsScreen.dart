
import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_svg/flutter_svg.dart';
import 'package:mobile/accesspermissions/pages/Emergencyrequistdetails.dart';
import 'package:mobile/accesspermissions/pages/accessrequestdetails_screen.dart';
import 'package:mobile/auth/cubitstates.dart/cubite.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/navigationbar.dart';
import 'package:mobile/notification/cubitstates/cubit.dart';
import 'package:mobile/notification/cubitstates/states.dart';
import 'package:mobile/notification/widgets/notificationcard.dart';

class NotificationsScreen extends StatefulWidget {
  const NotificationsScreen({super.key});

  @override
  State<NotificationsScreen> createState() => _NotificationsScreenState();
}

class _NotificationsScreenState extends State<NotificationsScreen> {
  final _scroll=ScrollController();
  bool isempty=false;
  bool _refreshing=false;
    Widget? page(int? requestId,String type, int?submissionId){
    if(((requestId==null&&submissionId==null )|| type.isEmpty)){return null;}

    switch(type){
      case 'ExamFilesReceived':
      return Navigationbar(currentindex: 2,);
      case'EmergencyAccess':
      if(requestId==null)return null;
      return Emergencyrequistdetails(accessRequestId: requestId,);
      case 'AccessRequested':
      case 'AccessExpired':
      case 'AccessClosed':
      case 'AccessExtended':
      case 'RequestAccepted':
      case 'RequestExpired':
      if(requestId==null)return null;
      return AccessrequestdetailsScreen(accessRequestId: requestId,);
      default:
      return null;}}
  Future<void> _open(String type,int? requestId,int?subjectid,int?submissionId,)async{
 final pages=page(requestId, type,submissionId);
 if(pages==null)return;
  final ok=await context.read<Cubiteauth>().ensureAccount(subjectid);
    if(ok&&mounted)
{  final route=PageRouteBuilder(
              transitionDuration: const Duration(milliseconds: 300),
              reverseTransitionDuration: const Duration(milliseconds: 300),
              transitionsBuilder: (context, animation, secondaryAnimation, child) {
                return FadeTransition(
                  opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                  child: child,);
                  
              },
              pageBuilder:(_, __, ___)=>pages);

  if(type=='ExamFilesReceived') {
  Navigator.pushAndRemoveUntil(context,route ,(route)=>false);
}else
{Navigator.push(context, route);
              
  }}}
  @override
  void initState() {
    super.initState();
    context.read<Notificationcubit>().load();
    _scroll.addListener((){
      if(_scroll.position.pixels>=_scroll.position.maxScrollExtent-200) context.read<Notificationcubit>().loadmore();
    });
    
  }
  @override
  void dispose() {
    
    _scroll.dispose();
    super.dispose();
  }
  bool _sameday(DateTime frist,DateTime seconde)=>(frist.day==seconde.day&&frist.month==seconde.month&&frist.year==seconde.year);
  String _group(DateTime time){
    if(_sameday(DateTime.now(), time))return 'اليوم';
    if(_sameday(DateTime.now().subtract(const Duration(days: 1)), time))return 'أمس';
    if(DateTime.now().difference(time).inDays<=7)return 'الأسبوع الماضي';
    if(DateTime.now().difference(time).inDays<=30)return'الشهر الماضي';
    return 'أقدم';
  }
  @override
  Widget build(BuildContext context) {
    return  
        SafeArea(child: Scaffold(
        backgroundColor: const Color(0xffF8FAFC),
        body: BlocBuilder<Notificationcubit,NotificationsState>(

          builder: (BuildContext context, state) {  
           final cubit=context.read<Notificationcubit>();
          return Column(
            children: [
              Container(
                  alignment: Alignment.center,
                    decoration: BoxDecoration(
                      color: const Color(0xffffffff),boxShadow: [BoxShadow(color: const Color(0xff000000).withOpacity(0.05),blurRadius: 15,spreadRadius: 0)]),
              
                child: Padding(
          padding: const EdgeInsets.only(bottom:  12,top: 20 ,right:24,left: 24 ),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Row(
                        children: [
                          GestureDetector(
                            onTap:(){
                          Navigator.pushReplacement(context,PageRouteBuilder(
                    transitionDuration: const Duration(milliseconds: 300),
                    reverseTransitionDuration: const Duration(milliseconds: 300),
                    transitionsBuilder: (context, animation, secondaryAnimation, child) {
                      return FadeTransition(
                        opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                        child: child,);
                        
                    },
                    pageBuilder:(_, animation, animationn){
                      return  Navigationbar();
                      
                    } ));
                                            } ,
                           
                       child: SvgPicture.asset('assets/images/icons/homescreen/eva_arrow-back-outline.svg')),
                       const SizedBox(width: 16,),
                      const Text('الإشعارات',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),),
                  
                        ],
                  
                      ),
                      if(cubit.notifications.isNotEmpty)
                      GestureDetector(
                        onTap: ()async {
                         await cubit.markeAllread();
                        },
                        child: const Text('تحديد الكل كمقروء',style: TextStyle(color: Color(0xff475569),fontSize: 12),),
                      )
          
                     
                  
          
                    ],
                  ),
                ),
              ),
              if(_refreshing)
              const LinearProgressIndicator(
                minHeight: 2,
                color: Color(0xff2B6CB0),
                backgroundColor: Color(0xffE2E8F0),
              ),
              if(state is NotificationsLoading||state is NotificationsInitial)
              Expanded(child: Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),))
              else if(state is NotificationsError)
              Expanded(child: Center(
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 40),
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Text(state.unauthorized?'انتهت الجلسة، سجل دخول من جديد':'حصلت مشكلة أثناء جلب الإشعارات، تأكد من الاتصال وحاول مرة تانية.',textAlign: TextAlign.center,style: const TextStyle(color: Color(0xff2B6CB0))),
                      TextButton(onPressed: (){
                        state.unauthorized?Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
                             transitionDuration: const Duration(milliseconds: 300),
                        reverseTransitionDuration: const Duration(milliseconds: 300),
                        transitionsBuilder: (context, animation, secondaryAnimation, child) {
                          return FadeTransition(
                            opacity: CurvedAnimation(parent: animation, curve: Curves.easeOut),
                            child: child,);
                            
                        },
                        pageBuilder:(_, animation, animationn){
                          return const AuthTypeScreen();
                          
                        } ),(route)=>false ):cubit.load();
                      }, child: Text(state.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',style: TextStyle(color: Color(0xff475569)),))
                  
                    ],
                  ),
                ),
              ))
             
             else if(cubit.notifications.isEmpty)
              Expanded(
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 40),
                  child: Align(
                    alignment: const Alignment(0, -.18),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      mainAxisAlignment: MainAxisAlignment.center,
                      crossAxisAlignment: CrossAxisAlignment.center,
                      children: [
                        SvgPicture.asset('assets/images/icons/notifications/streamline-plump-color_notification-alarm-snooze.svg'),
                        const SizedBox(height: 14,),
                        const Text.rich(TextSpan(text: 'صندوق الإشعارات فارغ',style: TextStyle(color: Color(0xff0B192C),fontSize: 18,fontWeight: FontWeight.w600),
                        )),
                        const SizedBox(height: 8,),
                        const Text.rich(
                          textAlign: TextAlign.center,
                          TextSpan(text: 'ستظهر هنا جميع التنبيهات الخاصة بطلبات الوصول، التقارير الطبية، وتحديثات حسابك فور حدوثها.'
                        ,style: TextStyle(color: Color(0xff475569),fontSize: 14,fontWeight: FontWeight.w400)))
                    
                      ],
                    ),
                  ),
                ),
              )
             else if(cubit.notifications.isNotEmpty)
              Expanded(
                child: Padding(
                  padding: const EdgeInsets.only(top: 24,right: 24,left: 24),
                  child: RefreshIndicator(
                    color: Colors.transparent,
                    backgroundColor: Colors.transparent,
                    
                    onRefresh: ()async {setState(() {
                      _refreshing=true;
                    }); await cubit.load();
                    if(mounted) {
                      setState(() {
                      _refreshing=false;
                    });
                    }  },
                    child: ListView.builder(
                      controller: _scroll,
                      physics: const AlwaysScrollableScrollPhysics(),
                      itemCount:cubit.notifications.length,
                      itemBuilder: (context,index){
                        final group=_group(cubit.notifications[index].createdAt);
                        bool show=index==0||(group !=_group(cubit.notifications[index-1].createdAt));
                        
                         return  Column(
                          crossAxisAlignment:CrossAxisAlignment.start ,
                           children: [
                            if (show)
                             Column(
                              children: [
                                SizedBox(height: 20,),
                                 Text(group,style: TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),),
                              ],
                            ),
                           
                            
                             Notificationcard(isread:cubit.notifications[index].isRead, type: cubit.notifications[index].type, title: cubit.notifications[index].title, body: cubit.notifications[index].body, time: cubit.notifications[index].createdAt,
                             ontap: ()async {
                               await cubit.markread(item: cubit.notifications[index]);
                               if(!mounted)return;
                               await _open(cubit.notifications[index].type,cubit.notifications[index].requestId,cubit.notifications[index].subjectPatientId,cubit.notifications[index].submissionId);
                               
                             },),
                             
                             Container(decoration: BoxDecoration(border: Border.all(color: const Color(0xffCBD5E1),width: .5)),)
                           ],
                         );
                    }),
                  ),
                ),
              ),
            ],
          );}
        ),
       ));
    
  }
}