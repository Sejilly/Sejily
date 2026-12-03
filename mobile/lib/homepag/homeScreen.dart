import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:mobile/homepag/accessRequestCard.dart';
import 'package:mobile/homepag/cubitstate/banner/cubit.dart';
import 'package:mobile/homepag/homeheader.dart';

class HomeScreen extends StatefulWidget {
  final VoidCallback fun;
  const HomeScreen({super.key, required this.fun});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  
 @override
  void initState() {
    // TODO: implement initState
    super.initState();
      context.read<Bannercubit>().load();
  }
  @override
  Widget build(BuildContext context) {
    return  Scaffold(
      backgroundColor: Color(0xffF8FAFC),
      body: SafeArea(
        child: SingleChildScrollView(
          child: Column(
            children: [
              Homeheader(),
              AccessRequestCard(fun: widget.fun,)

              
            ],
          ),
        ),
      ),
    );
  }
}