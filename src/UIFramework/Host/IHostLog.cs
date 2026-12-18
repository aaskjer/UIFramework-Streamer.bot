namespace UIFramework
{
    /// <summary>
    /// Where the framework writes its log lines. The stub forwards to CPH.LogInfo/LogWarn/LogError; the preview
    /// writes to the console. The framework never talks to Streamer.bot directly.
    /// </summary>
    public interface IHostLog
    {
        /// <summary>Writes an information line; the message carries the log prefix itself.</summary>
        void Info(string message);
        /// <summary>Writes a warning line; the message carries the log prefix itself.</summary>
        void Warn(string message);
        /// <summary>Writes an error line; the message carries the log prefix itself.</summary>
        void Error(string message);
    }
}
