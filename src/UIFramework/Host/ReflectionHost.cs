using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// Lets a host talk to the framework without referencing the DLL at compile time: the stub passes any
/// object, and the methods it happens to have are used. Every method is optional, every value is a string,
/// so the stub compiles inside Streamer.bot with no reference and the import stays self-contained.
/// <code>
///   void   Log(string level, string message)     // "info" | "warn" | "error"
///   void   OnSaved(string settingsJson)
///   string Test(string name, string settingsJson)
///   string ReadTable(string key)                 // JSON array of row objects
///   string EmoteSources()                        // JSON: twitchUserId, clientId, token (for emote pictures)
///   string Validate(string settingsJson)         // problems before a save, one per line; null = fine
///   string Groups()                              // JSON array of Streamer.bot's group names (stub 0.3.2 and on)
///   string Options(string key, string settingsJson) // a dropdown's options from the project (stub 0.3.3 and on)
///   string GetGlobal(string name)                // a persisted global of Streamer.bot (stub 0.3.3 and on)
///   void   SetGlobal(string name, string value)  // writes it; "" clears it
///   string ActionStates(string ids)              // the watched actions: there, enabled? (stub 0.3.5 and on)
///   void   SetAction(string id, bool enabled)    // enables or disables one
///   IEnumerable&lt;string&gt; ReadLogLines()          // or string[] / List&lt;string&gt;; null = no Log page
///   string WindowLogPrefix()                     // the prefix of the window's log lines, where it declares none
/// </code>
/// </summary>
public sealed class ReflectionHost : IHostLog, IHostHooks
{
    private readonly object _host;
    private readonly MethodInfo _log, _onSaved, _test, _readTable, _readLog, _emoteSources, _validate, _groups, _options, _getGlobal, _setGlobal, _actionStates, _setAction;

    /// <summary>Looks up once which of these methods <paramref name="host"/> has, by name and parameters.</summary>
    public ReflectionHost(object host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        Type type = host.GetType();
        _log = Find(type, "Log", typeof(string), typeof(string));
        _onSaved = Find(type, "OnSaved", typeof(string));
        _test = Find(type, "Test", typeof(string), typeof(string));
        _readTable = Find(type, "ReadTable", typeof(string));
        _readLog = Find(type, "ReadLogLines");
        _emoteSources = Find(type, "EmoteSources");
        _validate = Find(type, "Validate", typeof(string));
        _groups = Find(type, "Groups");
        _options = Find(type, "Options", typeof(string), typeof(string));
        _getGlobal = Find(type, "GetGlobal", typeof(string));
        _setGlobal = Find(type, "SetGlobal", typeof(string), typeof(string));
        _actionStates = Find(type, "ActionStates", typeof(string));
        _setAction = Find(type, "SetAction", typeof(string), typeof(bool));
    }

    private static MethodInfo Find(Type type, string name, params Type[] parameters) =>
        type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, parameters, null);

    /// <summary>The prefix the settings action writes its log lines with (a stub from 0.3.0 on), or null.</summary>
    public string HostLogPrefix()
    {
        try
        {
            return Find(_host.GetType(), "WindowLogPrefix")?.Invoke(_host, null) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The host's <c>Log</c> with "info"; dropped where it has none or it fails.</summary>
    public void Info(string message) => Log("info", message);
    /// <summary>The host's <c>Log</c> with "warn"; dropped where it has none or it fails.</summary>
    public void Warn(string message) => Log("warn", message);
    /// <summary>The host's <c>Log</c> with "error"; dropped where it has none or it fails.</summary>
    public void Error(string message) => Log("error", message);

    private void Log(string level, string message)
    {
        if (_log == null)
            return;
        try
        {
            _log.Invoke(_host, [level, message]);
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
        }
    }

    /// <summary>Hands the settings to the host's <c>OnSaved</c> as JSON, where it has one;
    /// what that throws comes through.</summary>
    public void OnSaved(JObject settings)
    {
        if (_onSaved == null)
            return;
        _onSaved.Invoke(_host, [settings.ToString(Newtonsoft.Json.Formatting.None)]);
    }

    /// <summary>The host's <c>Test</c> with the settings as JSON, or null where it has none;
    /// what that throws comes through.</summary>
    public string Test(string name, JObject settings)
    {
        if (_test == null)
            return null;
        return _test.Invoke(_host, [name, settings.ToString(Newtonsoft.Json.Formatting.None)]) as string;
    }

    /// <summary>Null: a settings action builds no page of its own.</summary>
    public FrameworkElement BuildPage(string pageId, PageContext context) => null;

    /// <summary>The host's <c>ReadLogLines</c> as entries, blank lines left out; null where it has none or gives
    /// none. What it throws comes through.</summary>
    public IEnumerable<LogEntry> ReadLog()
    {
        if (_readLog == null)
            return null;
        var lines = _readLog.Invoke(_host, null) as IEnumerable;
        if (lines == null)
            return null;
        return lines.Cast<object>().Select(l => l?.ToString()).Where(l => !string.IsNullOrWhiteSpace(l)).Select(LogEntry.Parse).ToList();
    }

    /// <summary>The host's <c>ReadTable</c>, or null where it has none; what that throws comes through.</summary>
    public string ReadTable(string key)
    {
        if (_readTable == null)
            return null;
        return _readTable.Invoke(_host, [key]) as string;
    }

    /// <summary>The host's <c>Validate</c> with the settings as JSON, or null where it has none;
    /// what that throws comes through.</summary>
    public string Validate(JObject settings)
    {
        if (_validate == null)
            return null;
        return _validate.Invoke(_host, [settings.ToString(Newtonsoft.Json.Formatting.None)]) as string;
    }

    /// <summary>The host's <c>EmoteSources</c>, or null where it has none or it fails.</summary>
    public string EmoteSources()
    {
        if (_emoteSources == null)
            return null;
        try
        {
            return _emoteSources.Invoke(_host, null) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The host's <c>Groups</c>, or null where it has none or it fails. A settings action before stub 0.3.2
    /// has no Groups: the group fields then suggest nothing, as before.</summary>
    public string Groups()
    {
        if (_groups == null)
            return null;
        try
        {
            return _groups.Invoke(_host, null) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    // A settings action before stub 0.3.3 has neither Options nor the globals: a dropdown that asks for its options
    // then has none, and a setting kept in a global is shown locked.
    /// <summary>The host's <c>Options</c> with the settings as JSON (an empty object for none), or null where it has
    /// none or it fails.</summary>
    public string Options(string key, JObject settings)
    {
        if (_options == null)
            return null;
        try
        {
            return _options.Invoke(_host, [key, (settings ?? []).ToString(Newtonsoft.Json.Formatting.None)]) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Whether the host has both <c>GetGlobal</c> and <c>SetGlobal</c>.</summary>
    public bool HasGlobals => _getGlobal != null && _setGlobal != null;

    /// <summary>The host's <c>GetGlobal</c>, or null where it has none or it fails.</summary>
    public string GetGlobal(string name)
    {
        if (_getGlobal == null)
            return null;
        try
        {
            return _getGlobal.Invoke(_host, [name]) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Hands the value (null as "") to the host's <c>SetGlobal</c>;
    /// false where it has none or it threw.</summary>
    public bool SetGlobal(string name, string value)
    {
        if (_setGlobal == null)
            return false;
        try
        {
            _setGlobal.Invoke(_host, [name, value ?? ""]);
            return true;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return false;
        }
    }

    // A settings action before stub 0.3.5 knows neither: every watched action then counts as enabled.
    /// <summary>The host's <c>ActionStates</c> (null ids as ""), or null where it has none or it fails.</summary>
    public string ActionStates(string ids)
    {
        if (_actionStates == null)
            return null;
        try
        {
            return _actionStates.Invoke(_host, [ids ?? ""]) as string;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Hands the switch to the host's <c>SetAction</c>; false where it has none or it threw.</summary>
    public bool SetAction(string id, bool enabled)
    {
        if (_setAction == null)
            return false;
        try
        {
            _setAction.Invoke(_host, [id, enabled]);
            return true;
        }
        // The host's own code, called through reflection: whatever it throws stays here.
        catch (Exception)
        {
            return false;
        }
    }
}
