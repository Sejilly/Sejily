import 'package:flutter/material.dart';

class Loadeing extends StatefulWidget {
  const Loadeing({super.key});

  @override
  State<Loadeing> createState() => _LoadeingState();
}

class _LoadeingState extends State<Loadeing> with SingleTickerProviderStateMixin{
  late final AnimationController _load;
  @override
  void initState() {
    super.initState();
    // TODO: implement initState
    
    _load=AnimationController(vsync: this,duration: const Duration(milliseconds: 1500))..repeat();
  }
  @override
  void dispose() {
    // TODO: implement dispose
    _load.dispose();
    super.dispose();
  }
  @override
  Widget build(BuildContext context) {
    return   Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('الشرح المبسط للنتائج',style: TextStyle(color: Color(0xff0B192C),fontSize: 16),),
            SizedBox(height: 8,),
            Text('جاري إعداد الشرح المبسط بناءً على البيانات المستخرجة من تقريرك…',style: TextStyle(color:Color(0xff475569)),),
            Padding(
              padding: const EdgeInsets.only(top: 20),
              child: _bar(.85),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 16),
              child: _bar(0.734),
            ),
            _bar(.7542),
            Padding(
              padding: const EdgeInsets.only(top: 16,bottom: 20),
              child: _bar(.569),
            )

          ],
        );
  }


  Widget _bar(double widthFactor){
  return Align(
      alignment: AlignmentDirectional.centerStart,
      child: FractionallySizedBox(
        widthFactor:widthFactor ,
        child: AnimatedBuilder(
          animation:  _load, 
          builder: (context, child) {
            final x=-3+4*_load.value;
            return Container(
            height: 10,
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(25),
              gradient: LinearGradient(
                begin: Alignment(x, 0),
                end: Alignment(x+2, 0),
                colors: [Color(0xffF3F1F1),Color(0xffDBDBDB)])
            ),
            );
          },),
      ),
    );
}
}
