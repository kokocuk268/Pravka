using System;

namespace Pravka {
 // A temporary pause is session-only and independent of the saved master switch.
 internal sealed class TimedPause {
  public DateTime? UntilUtc { get; private set; }

  public void Start(DateTime nowUtc, int minutes) {
   if (minutes <= 0) throw new ArgumentOutOfRangeException("minutes");
   UntilUtc = nowUtc.AddMinutes(minutes);
  }

  public bool IsActive(DateTime nowUtc) {
   return UntilUtc.HasValue && nowUtc < UntilUtc.Value;
  }

  public bool Expire(DateTime nowUtc) {
   if (!UntilUtc.HasValue || IsActive(nowUtc)) return false;
   Cancel();
   return true;
  }

  public void Cancel() { UntilUtc = null; }

  public bool AllowsCorrection(bool masterEnabled, DateTime nowUtc) {
   return masterEnabled && !IsActive(nowUtc);
  }
 }
}
