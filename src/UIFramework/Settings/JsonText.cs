using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>JSON a game answers with, read the way the settings file is: a text that looks like a date stays the
    /// text it is. Json.NET's own Parse turns "2026-11-10T20:15:00" into a date, which a table cell or a field then
    /// showed as "11/10/2026 20:15:00".</summary>
    public static class JsonText
    {
        /// <summary>Any JSON value; a text that is no JSON throws.</summary>
        public static JToken Parse(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                return JToken.Load(reader);
        }

        /// <summary>An object, read as <see cref="Parse"/> reads; a text that holds no object throws.</summary>
        internal static JObject Object(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                return JObject.Load(reader);
        }

        /// <summary>A file's text. A file another program holds for a moment (Streamer.bot or a project's action
        /// writing it) is tried again; one that is not there is not.</summary>
        public static string ReadFile(string path)
        {
            for (int attempt = 1; ; attempt++)
            {
                try { return File.ReadAllText(path); }
                catch (IOException ex) when (attempt < 5 && !(ex is FileNotFoundException)) { System.Threading.Thread.Sleep(40); }
            }
        }
    }
}
