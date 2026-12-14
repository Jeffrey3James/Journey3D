using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SaveSystem
{
    /// <summary>
    /// No test framework needed: call FileDataServiceSelfTest.Run() from a console app or a Unity menu item and read the report.
    /// Ends with "ALL PASSED" when everything held. Uses a temp folder and a fake serializer, so it needs no engine.
    /// </summary>
    public static class FileDataServiceSelfTest
    {
        static int failures;
        static StringBuilder log;

        static void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        /// <summary>Keeps objects in memory and writes a token to the file: tests the file logic, not a text format.</summary>
        sealed class FakeSerializer : ISerializer
        {
            readonly Dictionary<string, object> store = new Dictionary<string, object>();
            int next;
            public string Serialize<T>(T value) { string token = "token-" + (next++); store[token] = value; return token; }
            public T Deserialize<T>(string text) { return (T)store[text]; }
        }

        public static string Run()
        {
            failures = 0;
            log = new StringBuilder();
            string folder = Path.Combine(Path.GetTempPath(), "journey3d-save-test-" + Guid.NewGuid().ToString("N"));
            try { Tests(folder); }
            catch (Exception e) { Check(false, "threw " + e.GetType().Name + ": " + e.Message); }
            finally { try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch { } }
            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        static void Tests(string folder)
        {
            var svc = new FileDataService(folder, new FakeSerializer());

            Check(!svc.ListSaves().Any(), "a missing folder lists no saves (and does not throw)");

            var a = new GameData { playerName = "Zed", CurrentLevelName = "Demo", hasSave = true };
            svc.Save(a);
            Check(Directory.Exists(folder), "Save creates the folder");
            Check(svc.ListSaves().SequenceEqual(new[] { "Zed" }), "the save shows in the list");
            Check(ReferenceEquals(svc.Load("Zed"), a), "Load returns what Save wrote");

            svc.Save(new GameData { playerName = "amy" });
            svc.Save(new GameData { playerName = "Bob" });
            Check(svc.ListSaves().SequenceEqual(new[] { "amy", "Bob", "Zed" }), "list is alphabetical, ignoring case");

            var a2 = new GameData { playerName = "Zed", CurrentLevelName = "Cave" };
            svc.Save(a2);
            Check(ReferenceEquals(svc.Load("Zed"), a2), "saving the same name overwrites");
            Check(svc.ListSaves().Count() == 3, "overwriting does not add a second file");
            Check(Directory.GetFiles(folder, "*.tmp").Length == 0, "no temp file is left behind");

            bool threw = false;
            try { svc.Save(new GameData { playerName = "Zed" }, false); } catch (IOException) { threw = true; }
            Check(threw, "overwrite: false refuses an existing save");

            threw = false;
            try { svc.Load("nobody"); } catch (FileNotFoundException) { threw = true; }
            Check(threw, "Load of a missing save throws FileNotFoundException");

            svc.Delete("Bob");
            Check(svc.ListSaves().SequenceEqual(new[] { "amy", "Zed" }), "Delete removes one save");
            svc.Delete("Bob");
            Check(svc.ListSaves().Count() == 2, "deleting a missing save does nothing");

            string evil = svc.PathFor("../../escape");
            Check(Path.GetFullPath(evil).StartsWith(Path.GetFullPath(folder)), "a name with ../ cannot leave the save folder");

            threw = false;
            try { svc.Save(new GameData { playerName = "  " }); } catch (ArgumentException) { threw = true; }
            Check(threw, "a blank name is refused");

            svc.DeleteAll();
            Check(!svc.ListSaves().Any(), "DeleteAll clears every save");
        }
    }
}
