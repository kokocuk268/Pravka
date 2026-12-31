using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Pravka {
 static class DictionaryDataTests {
  static string[] Capture(string root,out bool cached) {
   var result=new List<string>();
   cached=DictionaryData.Load(root,(w,f)=>result.Add("F|"+w+"|"+f),w=>result.Add("R|"+w),(w,r)=>result.Add("C|"+w+"|"+r));
   return result.ToArray();
  }
  internal static void Run(Action<string,bool,string> check) {
   string folder=Path.Combine(Path.GetTempPath(),"pravka-dictionary-"+Guid.NewGuid().ToString("N"));
   try {
    string data=Path.Combine(folder,"data");Directory.CreateDirectory(data);
    File.WriteAllLines(Path.Combine(data,"ru_50k.txt"),new[]{"привет 1000","дела 75","привет 999","неверно  42"},Encoding.UTF8);
    File.WriteAllLines(Path.Combine(data,"en_50k.txt"),new[]{"world 500","hello 24","mixed 1","debt -5"},Encoding.UTF8);
    File.WriteAllLines(Path.Combine(data,"ru_recognition_150k.txt"),new[]{"словарь 1","молоко"},Encoding.UTF8);
    File.WriteAllLines(Path.Combine(data,"protected_words.txt"),new[]{"# comment"," API "},Encoding.UTF8);
    File.WriteAllLines(Path.Combine(data,"corrections.txt"),new[]{"wrold=world","првиет=привет"},Encoding.UTF8);
    bool used;string[] text=Capture(folder,out used);
    check("dictionary cache absent: original text loader",!used,"");
    DictionaryData.Compile(folder);string[] binary=Capture(folder,out used);
    check("dictionary binary and text entries identical and ordered",used&&binary.SequenceEqual(text),"");
    string cache=Path.Combine(data,DictionaryData.CacheName);byte[] bytes=File.ReadAllBytes(cache);
    DictionaryData.Compile(folder);
    check("dictionary binary generation deterministic",bytes.SequenceEqual(File.ReadAllBytes(cache)),"");
    File.AppendAllText(Path.Combine(data,"en_50k.txt"),"added 12"+Environment.NewLine);
    string[] updated=Capture(folder,out used);
    check("dictionary text edit invalidates cache",!used&&updated.Contains("F|added|12"),"");
    DictionaryData.Compile(folder);bytes=File.ReadAllBytes(cache);bytes[bytes.Length-1]^=1;File.WriteAllBytes(cache,bytes);
    string[] corrupt=Capture(folder,out used);
    check("dictionary corrupt payload falls back to canonical text",!used&&corrupt.SequenceEqual(updated),"");
    DictionaryData.Compile(folder); bytes=File.ReadAllBytes(cache);
    // A structurally invalid count with a valid payload digest must also fall back.
    Buffer.BlockCopy(BitConverter.GetBytes(-1),0,bytes,72,4);
    using(var sha=SHA256.Create()) Buffer.BlockCopy(sha.ComputeHash(bytes,72,bytes.Length-72),0,bytes,40,32);
    File.WriteAllBytes(cache,bytes);
    check("dictionary invalid structure with valid hash falls back",Capture(folder,out used).SequenceEqual(updated)&&!used,"");
    File.WriteAllBytes(cache,new byte[]{1,2,3});
    check("dictionary truncated cache falls back",Capture(folder,out used).SequenceEqual(updated)&&!used,"");
   } catch(Exception error){check("dictionary cache tests complete",false,error.ToString());}
   finally{try{if(Directory.Exists(folder))Directory.Delete(folder,true);}catch{}}
  }
 }
}
