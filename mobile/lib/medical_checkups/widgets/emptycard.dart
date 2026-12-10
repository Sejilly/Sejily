import 'package:flutter/material.dart';
import 'package:flutter_svg/svg.dart';

class Emptycard extends StatelessWidget {
  final String title,description;
  const Emptycard({super.key, required this.title, required this.description});

  @override
  Widget build(BuildContext context) {
    return Expanded(
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 5),
                  child: Align(
                    alignment: const Alignment(0, -.18),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      mainAxisAlignment: MainAxisAlignment.center,
                      crossAxisAlignment: CrossAxisAlignment.center,
                      children: [
                        SvgPicture.asset('assets/images/icons/medical_checkups/energy-icons_folder-search-48.svg'),
                        const SizedBox(height: 16,),
                         Text.rich(TextSpan(text:title ,style: const TextStyle(color: Color(0xff0B192C),fontSize: 16,fontWeight: FontWeight.w600),
                        )),
                        const SizedBox(height: 8,),
                         Text.rich(
                          textAlign: TextAlign.center,
                          TextSpan(text: description
                        ,style: const TextStyle(color: Color(0xff475569),fontSize: 14,fontWeight: FontWeight.w400)))
                    
                      ],
                    ),
                  ),
                ),
              );
  }
}