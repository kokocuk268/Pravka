using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Pravka {
 // Generated cache: the canonical, human-readable dictionaries remain the source of truth.
 // No user exceptions or typed text are included. Invalid, stale or absent cache -> text.
 internal static class DictionaryData {
  internal const string CacheName = "dictionary.bin";
  const int Magic = 0x314B5650; // PVK1
  const int Version = 1;
  const int MaxBytes = 16 * 1024 * 1024;
  const int MaxEntries = 500000;
  static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
  static readonly string[] Names = { "ru_50k.txt", "en_50k.txt", "ru_recognition_150k.txt", "protected_words.txt", "corrections.txt" };
  struct Freq { public string Word; public long Value; }
  struct Correction { public string Input, Output; }
  sealed class Snapshot {
   public Freq[] Frequencies; public string[] Recognition; public Correction[] Corrections;
  }

  static string Data(string root, string name) { return Path.Combine(root, "data", name); }
  static byte[] Hash(byte[] bytes) { using(var sha=SHA256.Create()) return sha.ComputeHash(bytes); }
  static byte[] Fingerprint(string root) {
   using(var stream=new MemoryStream()) {
    foreach(string name in Names) {
     string path=Data(root,name);
     if (!File.Exists(path)) { stream.WriteByte(0); continue; }
     stream.WriteByte(1);
     using(var sha=SHA256.Create()) using(var file=File.OpenRead(path)) {
      byte[] digest=sha.ComputeHash(file); stream.Write(digest,0,digest.Length);
     }
    }
    return Hash(stream.ToArray());
   }
  }

  static void ReadText(string root, Action<string,long> frequency, Action<string> recognition, Action<string,string> correction) {
   foreach (string language in new[] { "ru", "en" }) {
    foreach (string line in File.ReadLines(Data(root, language + "_50k.txt"), Encoding.UTF8)) {
     int separator=line.IndexOf(' '); long count;
     if(separator<0 || line.IndexOf(' ',separator+1)>=0) continue;
     string word=line.Substring(0,separator);
     if(word.All(Char.IsLetter) && Int64.TryParse(line.Substring(separator+1),out count)) frequency(word,count);
    }
   }
   string recognitionPath=Data(root,"ru_recognition_150k.txt");
   if(File.Exists(recognitionPath)) foreach(string line in File.ReadLines(recognitionPath,Encoding.UTF8)) {
    int separator=line.IndexOf(' ');
    string word=separator<0?line:line.Substring(0,separator);
    if(word.Length>0 && word.All(Char.IsLetter)) recognition(word);
   }
   string protectedPath=Data(root,"protected_words.txt");
   if(File.Exists(protectedPath)) foreach(string line in File.ReadLines(protectedPath,Encoding.UTF8)) {
    string word=line.Trim().ToLowerInvariant();
    if(word.Length>0 && word[0]!='#' && word.All(Char.IsLetter)) recognition(word);
   }
   string correctionsPath=Data(root,"corrections.txt");
   if(File.Exists(correctionsPath)) foreach(string line in File.ReadLines(correctionsPath,Encoding.UTF8)) {
    string value=line.Trim();
    if(value.Length==0 || value[0]=='#') continue;
    int equals=value.IndexOf('=');
    if(equals>0 && equals<value.Length-1) correction(value.Substring(0,equals).ToLowerInvariant(),value.Substring(equals+1));
   }
  }

  static void WriteVarLong(BinaryWriter writer,long value) {
   ulong bits=unchecked((ulong)((value<<1)^(value>>63)));
   while(bits>=128){writer.Write((byte)((bits&127)|128));bits>>=7;}
   writer.Write((byte)bits);
  }
  static long ReadVarLong(BinaryReader reader) {
   ulong bits=0;
   for(int shift=0;shift<64;shift+=7) {
    byte b=reader.ReadByte();
    if(shift==63 && b>1) throw new InvalidDataException("Invalid frequency");
    bits|=(ulong)(b&127)<<shift;
    if((b&128)==0) return unchecked((long)((bits>>1)^(0UL-(bits&1))));
   }
   throw new InvalidDataException("Invalid frequency");
  }
  static int ReadCount(BinaryReader reader) {
   int count=reader.ReadInt32();
   if(count<0 || count>MaxEntries) throw new InvalidDataException("Invalid dictionary entry count");
   return count;
  }

  static Snapshot TryRead(string root) {
   try {
    string path=Data(root,CacheName);
    if(!File.Exists(path)) return null;
    long size=new FileInfo(path).Length;
    if(size<72 || size>MaxBytes) return null;
    byte[] all=File.ReadAllBytes(path);
    using(var stream=new MemoryStream(all,false)) using(var reader=new BinaryReader(stream,Utf8)) {
     if(reader.ReadInt32()!=Magic || reader.ReadInt32()!=Version) return null;
     if(!reader.ReadBytes(32).SequenceEqual(Fingerprint(root))) return null;
     byte[] expected=reader.ReadBytes(32);
     using(var sha=SHA256.Create()) if(!sha.ComputeHash(all,72,all.Length-72).SequenceEqual(expected)) return null;
     var snapshot=new Snapshot();
     snapshot.Frequencies=new Freq[ReadCount(reader)];
     for(int i=0;i<snapshot.Frequencies.Length;i++) snapshot.Frequencies[i]=new Freq{Word=reader.ReadString(),Value=ReadVarLong(reader)};
     snapshot.Recognition=new string[ReadCount(reader)];
     for(int i=0;i<snapshot.Recognition.Length;i++) snapshot.Recognition[i]=reader.ReadString();
     snapshot.Corrections=new Correction[ReadCount(reader)];
     for(int i=0;i<snapshot.Corrections.Length;i++) snapshot.Corrections[i]=new Correction{Input=reader.ReadString(),Output=reader.ReadString()};
     if(stream.Position!=stream.Length) return null;
     return snapshot;
    }
   } catch(InvalidDataException) { return null; } catch(IOException) { return null; } catch(UnauthorizedAccessException) { return null; }
   catch(ArgumentException) { return null; } catch(FormatException) { return null; } catch(OverflowException) { return null; }
  }

  // The return value permits reproducible testing; the engine's behavior is identical either way.
  internal static bool Load(string root,Action<string,long> frequency,Action<string> recognition,Action<string,string> correction) {
   var snapshot=TryRead(root);
   if(snapshot==null) { ReadText(root,frequency,recognition,correction); return false; }
   foreach(var entry in snapshot.Frequencies) frequency(entry.Word,entry.Value);
   foreach(string word in snapshot.Recognition) recognition(word);
   foreach(var entry in snapshot.Corrections) correction(entry.Input,entry.Output);
   return true;
  }
  internal static void Compile(string root) {
   byte[] fingerprint=Fingerprint(root);
   var frequencies=new List<Freq>(); var recognition=new List<string>(); var corrections=new List<Correction>();
   ReadText(root,(w,f)=>frequencies.Add(new Freq{Word=w,Value=f}),w=>recognition.Add(w),(w,r)=>corrections.Add(new Correction{Input=w,Output=r}));
   byte[] payload;
   using(var stream=new MemoryStream()) {
    using(var writer=new BinaryWriter(stream,Utf8)) {
     writer.Write(frequencies.Count); foreach(var entry in frequencies){writer.Write(entry.Word);WriteVarLong(writer,entry.Value);}
     writer.Write(recognition.Count); foreach(string entry in recognition) writer.Write(entry);
     writer.Write(corrections.Count); foreach(var entry in corrections){writer.Write(entry.Input);writer.Write(entry.Output);}
     writer.Flush(); payload=stream.ToArray();
    }
   }
   if(payload.Length+72>MaxBytes || frequencies.Count>MaxEntries || recognition.Count>MaxEntries || corrections.Count>MaxEntries) throw new InvalidDataException("Dictionary cache capacity exceeded");
   if(!fingerprint.SequenceEqual(Fingerprint(root))) throw new IOException("Dictionary changed during compilation");
   string path=Data(root,CacheName), temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try {
    using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
    using(var writer=new BinaryWriter(file,Utf8)) {
     writer.Write(Magic);writer.Write(Version);writer.Write(fingerprint);writer.Write(Hash(payload));writer.Write(payload);
    }
    if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
   } finally { if(File.Exists(temp)) File.Delete(temp); }
  }
 }
}
