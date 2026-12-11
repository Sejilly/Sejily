import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/auth/pages/auth_type_screen.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestcubit.dart';
import 'package:mobile/medical_checkups/cubitstates/mytest/mytestsstates.dart';
import 'package:mobile/medical_checkups/widgets/Mytests_card.dart';

import 'package:mobile/medical_checkups/widgets/emptycard.dart';

class Mytests extends StatefulWidget {
  final Future<void> Function()  load;
   Mytests({super.key, required this.load});

  @override
  State<Mytests> createState() => _MytestsState();
}

class _MytestsState extends State<Mytests> {
 
  @override
  Widget build(BuildContext context) {
    return Theme(
      data: Theme.of(context).copyWith(shadowColor: Colors.transparent),
      child: RefreshIndicator(
        onRefresh: ()=>widget.load(),
        color: Colors.transparent,
        backgroundColor: Colors.transparent,
        strokeWidth: 0,
        
        child: BlocBuilder<Mytestscubit,Mytestsstates>(builder: (context,state){
          if(state is MytestsLoded ){
             if(state.item.isEmpty)
                       {return LayoutBuilder(builder:(context, constraints) =>
           SingleChildScrollView(physics: const AlwaysScrollableScrollPhysics(),
           child: ConstrainedBox(constraints: BoxConstraints(minHeight: constraints.maxHeight),
           child: const Expanded(child: const Emptycard( title: 'لا توجد فحوصات في سجلك بعد', description: 'بمجرد تأكيد الفحوصات المرسلة من المراكز الطبية، ستظهر هنا لتتمكن من الرجوع إليها في أي وقت.',)),),),);}

  
            return ListView.builder(
              physics: AlwaysScrollableScrollPhysics(),
              itemCount: state.item.length,
              itemBuilder: (context,index)=>MytestsCard(item:state.item[index],));
          } else if (state is Mytestsloading||state is Mytestsinial)
               { return  Center(child: CircularProgressIndicator(color: Color(0xff2B6CB0),),);}
                else if(state is MytestsError)
                {return Center(
                  child: Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 40),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(state.type==mytestError.unauthorized?'انتهت الجلسة، سجل دخول من جديد':state.type==mytestError.noInternet?'لا يوجد اتصال بالإنترنت':state.type==mytestError.server? 'حدث خطأ في الخادم، حاول لاحقًا':'حدث خطأ غير متوقع',textAlign: TextAlign.center,style: const TextStyle(color: Color(0xff2B6CB0)),),
                        TextButton(onPressed: (){
                          state.type==mytestError.unauthorized?Navigator.pushAndRemoveUntil(context,PageRouteBuilder(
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
                        }, child: Text(state.type==mytestError.unauthorized?'قم بتسجيل الدخول':'إعادة المحاولة',style: TextStyle(color: Color(0xff475569)),))
                    
                      ],
                    ),
                  ),
                );}return SizedBox.shrink();
        }), ),
    );
  }
}