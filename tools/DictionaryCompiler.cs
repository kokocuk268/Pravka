using System;
using System.IO;
using Pravka;

static class DictionaryCompiler {
 static int Main(string[] args) {
  try {
   if(args.Length!=1) throw new ArgumentException("Expected project root");
   DictionaryData.Compile(args[0]);
   Console.WriteLine("Compiled offline dictionary cache: "+new FileInfo(Path.Combine(args[0],"data",DictionaryData.CacheName)).Length+" bytes");
   return 0;
  } catch(Exception error) { Console.Error.WriteLine(error.Message); return 1; }
 }
}
