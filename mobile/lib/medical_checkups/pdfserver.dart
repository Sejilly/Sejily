import 'dart:convert';
import 'dart:typed_data';
import 'package:file_saver/file_saver.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:share_plus/share_plus.dart';
import 'package:universal_html/html.dart' as html;
import 'dart:io';
import 'package:dio/dio.dart';
import 'package:mobile/server.dart';
import 'package:open_filex/open_filex.dart';
import 'package:path_provider/path_provider.dart';

enum Pfdresult{success,notfound,policy, unauthorized, noInternet, server, unknown,error }
class Pdfserver {
  static String? _namefile(Headers header){
    final name=header.value('Content-Disposition');
    if(name==null)return null;
    var star = RegExp(r"filename\*=UTF-8''([^;]+)", caseSensitive: false).firstMatch(name);
    if(star!=null){
     try{
      return Uri.decodeComponent(star.group(1)!.trim());
      }catch(_){}
    }
   star=RegExp(r'filename="?([^";]+)"?',caseSensitive: false).firstMatch(name); 
   return star?.group(1)!.trim();

  }
  static Future<Pfdresult> download({required int fileId,required String filename})async{
    try{
      final responce=await server.get<List<int>>('/api/exam-files/patient/files/$fileId/pdf',
      options:Options(responseType: ResponseType.bytes, headers: {'Accept': 'application/pdf'},) );
      final bytes=responce.data;
      if(bytes==null||bytes.isEmpty)return Pfdresult.error;
      final name=_namefile(responce.headers)??'$filename${DateTime.now().millisecondsSinceEpoch}';
      final safename=name.replaceAll(RegExp(r'[\\/:*?"<>|]'), '_');
      if (kIsWeb) {
      final  blob=html.Blob([Uint8List.fromList(bytes)],'application/pdf');
      final url=html.Url.createObjectUrlFromBlob(blob);
      html.AnchorElement(href: url)..download=safename..click();
      html.Url.revokeObjectUrl(url);
     return Pfdresult.success;
       }
       await FileSaver.instance.saveAs(
        name: safename.replaceAll(RegExp(r'\.pdf$',caseSensitive: false), ''),
        bytes: Uint8List.fromList(bytes),
        ext: 'pdf',
        mimeType:MimeType.pdf);
      final dir=await getTemporaryDirectory();
      final file=File("${dir.path}/$safename");
       await file.writeAsBytes(bytes,flush: true);
       await Share.shareXFiles([XFile(file.path)]);
       await OpenFilex.open(file.path);
       
       return  Pfdresult.success;  }
       catch(e){
         
      int? statuscode=0;
      if(e is DioException){
        statuscode=e.response?.statusCode;
      }
       switch(statuscode){
        case null:
        return Pfdresult.noInternet;
        case 0:
        return Pfdresult.unknown;
        case 403:
        return Pfdresult.policy;
        case 401:
        return Pfdresult.unauthorized;
        case 404:
        case 410:
       return Pfdresult.notfound;
        default:
         return Pfdresult.server;
       }
       }
  }

}