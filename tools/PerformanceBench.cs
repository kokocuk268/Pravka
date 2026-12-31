using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Pravka;

static class PerformanceBench {
 sealed class Query {
  internal string Text; internal bool Spelling, Layout;
  internal Query(string text, bool spelling = true, bool layout = true) { Text=text; Spelling=spelling; Layout=layout; }
 }
 static string[] Words(string root, string language, int count) {
  return File.ReadLines(Path.Combine(root,"data",language+"_50k.txt"), Encoding.UTF8)
   .Select(line => line.Split(' ')[0].ToLowerInvariant())
   .Where(w => w.Length>=6 && w.Length<=10 && w.All(c => language=="ru" ? c>='а'&&c<='я'||c=='ё' : c>='a'&&c<='z'))
   .Distinct().Take(count).ToArray();
 }
 static string Swap(string w) {
  int i=Math.Max(1,w.Length/2-1);
  if(w[i]==w[i+1]) { i=-1; for(int j=1;j<w.Length-1;j++) if(w[j]!=w[j+1]){i=j;break;} }
  if(i<0) return w;
  var a=w.ToCharArray(); char t=a[i];a[i]=a[i+1];a[i+1]=t; return new string(a);
 }
 static List<Query> Corpus(string root) {
  var v=new List<Query>();
  foreach(string w in Words(root,"ru",1000).Concat(Words(root,"en",500))) {
   int i=Math.Max(1,w.Length/2); v.Add(new Query(Swap(w))); v.Add(new Query(w.Remove(i,1))); v.Add(new Query(w.Insert(i,w[i].ToString()))); v.Add(new Query(w));
  }
  foreach(string w in new[]{"ghbdtn","xnj","ltkftim","руддщ","ПРивет","HEllo","првиет","wrold","молоко","непонял","SuperName","hello@example.com","123456","слово","flibbertygibbet","щыфшхяёц"}) {
   v.Add(new Query(w));v.Add(new Query(w,false,true));v.Add(new Query(w,true,false));v.Add(new Query(w,false,false));
  }
  return v;
 }
 static string Digest(StringBuilder s) { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s.ToString()))).Replace("-","").ToLowerInvariant(); }
 static double Ms(long ticks){return ticks*1000.0/Stopwatch.Frequency;}
 static string Metric(double x){return x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture);}
 static long Percentile(long[] values,double p) { return values[Math.Max(0,(int)Math.Ceiling(values.Length*p)-1)]; }
 static string Run(Engine engine,List<Query> corpus,string name) {
  var samples=new long[corpus.Count]; var digest=new StringBuilder(); long cpu0=Process.GetCurrentProcess().TotalProcessorTime.Ticks;
  for(int i=0;i<corpus.Count;i++) {
   var q=corpus[i]; long start=Stopwatch.GetTimestamp(); Decision d=engine.Check(q.Text,q.Spelling,q.Layout); samples[i]=Stopwatch.GetTimestamp()-start;
   digest.Append(q.Text).Append('|').Append(q.Spelling).Append('|').Append(q.Layout).Append('|').Append(d.Text).Append('|').Append(d.Kind).Append('|').Append(d.Suggestion??"<null>").Append('\n');
  }
  double cpuMs=TimeSpan.FromTicks(Process.GetCurrentProcess().TotalProcessorTime.Ticks-cpu0).TotalMilliseconds;
  long total=samples.Sum(); Array.Sort(samples);
  Console.WriteLine(name+" queries="+samples.Length+" total_ms="+Metric(Ms(total))+" mean_ms="+Metric(Ms(total)/samples.Length)+" p50_ms="+Metric(Ms(Percentile(samples,.5)))+" p95_ms="+Metric(Ms(Percentile(samples,.95)))+" p99_ms="+Metric(Ms(Percentile(samples,.99)))+" max_ms="+Metric(Ms(samples[samples.Length-1]))+" cpu_ms="+Metric(cpuMs)+" digest="+Digest(digest));
  return Digest(digest);
 }
 static int Main(string[] args) {
  string root=AppDomain.CurrentDomain.BaseDirectory;
  // All data is synthetic or from the distributed public word lists, never live keystrokes.
  // Avoid user settings/exceptions by copying this benchmark only into an isolated worktree.
  if(File.Exists(Path.Combine(root,"exceptions.txt"))) { Console.Error.WriteLine("Benchmark requires a clean isolated directory without exceptions.txt.");return 1; }
  var sw=Stopwatch.StartNew(); var engine=new Engine(root); sw.Stop();
  long managed=GC.GetTotalMemory(true); using(var process=Process.GetCurrentProcess()){process.Refresh();Console.WriteLine("startup_ms="+Metric(sw.Elapsed.TotalMilliseconds)+" dictionary_words="+engine.Count+" managed_mib="+Metric(managed/1048576.0)+" private_mib="+Metric(process.PrivateMemorySize64/1048576.0)+" working_mib="+Metric(process.WorkingSet64/1048576.0));}
  var corpus=Corpus(root); string a=Run(engine,corpus,"mixed_first"), b=Run(engine,corpus,"mixed_repeat");
  if(a!=b){Console.Error.WriteLine("Repeated corpus returned different decisions.");return 2;}
  var repeat=new List<Query>(); var difficult=corpus.Where(q=>q.Text.Length>=6).Take(120).ToArray(); for(int i=0;i<20;i++)repeat.AddRange(difficult);
  Run(engine,repeat,"repeated_2400"); GC.KeepAlive(engine); return 0;
 }
}
