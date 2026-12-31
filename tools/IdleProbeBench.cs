using System;
using System.Diagnostics;
using System.Windows.Forms;
using Pravka;

// Compiled only by idle-benchmark.ps1 in a temporary instrumented source copy.
// The script removes all hook registrations, so user input is never observed.
static class IdleBenchmark {
 [STAThread] static int Main(string[] args) {
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  using(var form = new Form()) {
   form.ShowInTaskbar=false; var handle=form.Handle;
   using(var controller=new Controller(form,new Engine(args[0]))) {
    using(var context=new ApplicationContext()) using(var timer=new Timer()) using(var proc=Process.GetCurrentProcess()) {
     double cpu0=0; int probes0=0; var watch=new Stopwatch();
     timer.Interval=3000;
     int state=0;
     timer.Tick += (s,e) => {
      if(state==0){proc.Refresh();cpu0=proc.TotalProcessorTime.TotalMilliseconds;probes0=controller.IdleBenchmarkProbes;watch.Start();state++;timer.Interval=15000;}
      else {timer.Stop();watch.Stop();proc.Refresh();double cpu=proc.TotalProcessorTime.TotalMilliseconds-cpu0;Console.WriteLine("period_ms="+watch.ElapsedMilliseconds+" probe_starts="+(controller.IdleBenchmarkProbes-probes0)+" cpu_ms="+cpu.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+" private_mib="+(proc.PrivateMemorySize64/1048576.0).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));context.ExitThread();}
     };
     timer.Start();Application.Run(context);
    }
   }
  }
  return 0;
 }
}
