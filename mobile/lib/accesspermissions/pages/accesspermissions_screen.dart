import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/cubit.dart';
import 'package:mobile/accesspermissions/cubitstates/cubitstatesallrequist/states.dart';
import 'package:mobile/accesspermissions/widgets/accesspermissions_card.dart';
import 'package:mobile/accesspermissions/widgets/accesspermissions_header.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';

class AccesspermissionsScreen extends StatefulWidget {
  final int index;
  const AccesspermissionsScreen({required this.index,super.key});

  @override
  State<AccesspermissionsScreen> createState() => _AccesspermissionsScreenState();
}

class _AccesspermissionsScreenState extends State<AccesspermissionsScreen> {
  final _scroll=ScrollController();
  bool _refreshing=false;
  Map<String,String> typesmap={
    'الكل':'All',
    'نشطة':'Active',
    'معلقة':'Pending',
    'منتهية':'Expired',
    'لم تُقبَل':'NotAccepted'
  };
  
  late int selectionoption;
  
   @override
  void initState() {
    selectionoption=widget.index;
    // TODO: implement initState
    super.initState();
    context.read<Accesspermissionscubit>().load('All');
    _scroll.addListener((){
     if(_scroll.position.pixels>=_scroll.position.maxScrollExtent-200)context.read<Accesspermissionscubit>().loadmore();
      
    });
  }
  @override
  void dispose() {
   _scroll.dispose();
    super.dispose();
  }
  @override

  Widget build(BuildContext context) {
    
    List types=typesmap.entries.toList();
    final typeskeys=types.map((e)=>e.key).toList();
    final typesstatus=types.map((e)=>e.value).toList();
    return SafeArea(
      child: Scaffold(
        body:  Column(
          children: [
            AccesspermissionsHeader(types: typeskeys,selectionoption: selectionoption,ontap:
             (int value) {
              context.read<Accesspermissionscubit>().load(typesstatus[value]);
                setState(() { selectionoption=value;  });},),
             if(_refreshing)
              const LinearProgressIndicator(
                minHeight: 2,
                color: Color(0xff2B6CB0),
                backgroundColor: Color(0xffE2E8F0),
              ),
            
            BlocBuilder<Accesspermissionscubit,AccessRequestsState>(
              builder: (BuildContext context,  state) {  
              if(state is AccessRequestsLoaded) {
               debugPrint(' الداتا الطوارئ ${state.items.where((e) => e.isEmergency).length}');
                return 
                Expanded(
                  child: RefreshIndicator(
                    color: Color(0xff2B6CB0),
                    backgroundColor: Color(0xffF8FAFC),
                    onRefresh:  ()async {setState(() {
                        _refreshing=true;
                      }); 
                      await context.read<Accesspermissionscubit>().load(typesstatus[selectionoption],silent: true);
                      if(mounted) {
                        setState(() {
                        _refreshing=false;
                      });
                      }  },
                    child:(state.items.isEmpty)? 
                LayoutBuilder(builder:(context, constraints){
                  return SingleChildScrollView(
                   physics: AlwaysScrollableScrollPhysics(),
                   child:  ConstrainedBox(
                    constraints: BoxConstraints(minHeight: constraints.maxHeight),
                    child:const Center(child:  Text(
                    'لا توجد طلبات',
                         style: TextStyle(color: Color(0xff64748B)))),
                   ),
                  );
                },): Padding(
                      padding: const EdgeInsets.all(24),
                      
                      child: 
                      
                      ListView.builder(
                        physics: const AlwaysScrollableScrollPhysics(),
                        
                        controller: _scroll,
                        itemCount: state.items.length,
                        itemBuilder:(context, index) =>AccesspermissionsCard(status: typesstatus[selectionoption],item: state.items[index],)),
                        
                      ),
                  ),
                );
              
              }
              else if (state is Accesspermissionsloading||state is Accesspermissionsinial)
             { return  const Expanded(child: Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),));}
              else if(state is AccessRequestsError)
              {return Expanded(child: Center(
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
                          
                        } ),(route)=>false ):context.read<Accesspermissionscubit>().load(typesstatus[selectionoption]);
                      }, child: Text(state.type==AccessError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',style: TextStyle(color: Color(0xff475569)),))
                  
                    ],
                  ),
                ),
              ));}
              return SizedBox.shrink();
              }
              )
            
            
          ],
        ),
      ),
    );
  }
}