using System.Text;

namespace StroTheGoat.Distraction
{
    /// <summary>Same style as the other self-tests: call Run() and read the report. Ends with "ALL PASSED".</summary>
    public static class HearingSelfTest
    {
        public static string Run()
        {
            var log = new StringBuilder("distraction hearing\n");
            int failures = 0;
            System.Action<bool, string> check = delegate (bool ok, string what)
            {
                if (!ok) failures++;
                log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
            };

            var s = new SoundEvent(0f, 0f, 0f, 10f, 0.8f);
            float p;
            check(Hearing.Perceived(s, 11f, 0f, 0f) == 0f, "outside the radius it is silent");
            check(System.Math.Abs(Hearing.Perceived(s, 0f, 0f, 0f) - 0.8f) < 0.001f, "at the source it is full loudness");
            check(System.Math.Abs(Hearing.Perceived(s, 5f, 0f, 0f) - 0.4f) < 0.001f, "halfway out it is half as loud");
            check(Hearing.TryHear(s, 5f, 0f, 0f, 0.3f, out p) && p > 0.39f, "above the threshold it is heard");
            check(!Hearing.TryHear(s, 9f, 0f, 0f, 0.3f, out p), "below the threshold it is not");
            check(Hearing.Perceived(new SoundEvent(0f, 0f, 0f, 0f, 1f), 0f, 0f, 0f) == 0f, "a zero radius is never heard");

            var bus = new SoundBus();
            int got = 0;
            bus.Emitted += delegate (SoundEvent e) { got++; };
            bus.Emit(s);
            check(got == 1, "the bus delivers a sound to its listener");

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }
    }
}
